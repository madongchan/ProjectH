using UniCore.Layout;
using UnityEngine;
using UnityEngine.UI;

namespace Hamster.Game
{
    // 방을 작은 그림에 그린 뒤 정수 배로 화면에 띄운다
    [RequireComponent(typeof(Camera))]
    public sealed class PixelRoomCamera : MonoBehaviour
    {
        public const float PixelsPerUnit = 60f;
        private const int MinWidth = 540;
        private const int MinHeight = 720;
        private const float Elevation = 35.5f;
        private const float Azimuth = 45f;
        private const float Distance = 15f;

        [SerializeField] private Vector3 _focus;
        [SerializeField] private GameObject _output;
        [SerializeField] private RawImage _screen;

        private Camera _camera;
        private RenderTexture _target;
        private int _screenWidth;
        private int _screenHeight;

        public Vector3 Focus
        {
            get => _focus;
            set => _focus = value;
        }

        private Camera RoomCamera => _camera != null ? _camera : _camera = GetComponent<Camera>();

        public void Apply(int screenWidth, int screenHeight)
        {
            _screenWidth = screenWidth;
            _screenHeight = screenHeight;
            PixelGrid grid = PixelGrid.Fit(screenWidth, screenHeight, MinWidth, MinHeight);

            Release();
            _target = new RenderTexture(grid.Width, grid.Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave,
            };
            RoomCamera.targetTexture = _target;
            RoomCamera.orthographicSize = grid.Height * 0.5f / PixelsPerUnit;

            // 남는 픽셀이 홀수여도 반 픽셀에 걸리지 않게 왼쪽 아래 기준으로 정수 위치에 놓는다
            RectTransform rect = _screen.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(grid.Width * grid.Scale, grid.Height * grid.Scale);
            rect.anchoredPosition = new Vector2(
                (screenWidth - grid.Width * grid.Scale) / 2,
                (screenHeight - grid.Height * grid.Scale) / 2);
            _screen.texture = _target;
            _output.SetActive(true);
            SnapPosition();
        }

        public void SnapPosition()
        {
            Quaternion rotation = Quaternion.Euler(Elevation, Azimuth, 0f);
            Vector3 position = _focus - rotation * Vector3.forward * Distance;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            Vector3 forward = rotation * Vector3.forward;
            transform.SetPositionAndRotation(
                right * PixelGrid.Snap(Vector3.Dot(position, right), PixelsPerUnit)
                    + up * PixelGrid.Snap(Vector3.Dot(position, up), PixelsPerUnit)
                    + forward * Vector3.Dot(position, forward),
                rotation);
        }

        private void LateUpdate()
        {
            if (Screen.width != _screenWidth || Screen.height != _screenHeight)
            {
                Apply(Screen.width, Screen.height);
            }
            SnapPosition();
        }

        private void OnDisable()
        {
            Release();
            _screenWidth = 0;
        }

        private void Release()
        {
            if (_target == null)
            {
                return;
            }
            RoomCamera.targetTexture = null;
            if (_screen != null)
            {
                _screen.texture = null;
            }
            _target.Release();
            if (Application.isPlaying)
            {
                Destroy(_target);
            }
            else
            {
                DestroyImmediate(_target);
            }
            _target = null;
        }
    }
}
