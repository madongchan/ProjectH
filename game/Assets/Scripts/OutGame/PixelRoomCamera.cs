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

            // 남는 화면 픽셀에도 배경이 그려지도록 모자라면 더 크게 그려 가장자리를 화면 밖에 둔다.
            // 짝수여야 픽셀 경계가 카메라를 맞춘 격자에 놓인다
            int width = Even((screenWidth + grid.Scale - 1) / grid.Scale);
            int height = Even((screenHeight + grid.Scale - 1) / grid.Scale);

            Release();
            _target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave,
            };
            RoomCamera.targetTexture = _target;
            RoomCamera.orthographicSize = height * 0.5f / PixelsPerUnit;

            RectTransform rect = _screen.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(width * grid.Scale, height * grid.Scale);
            rect.anchoredPosition = new Vector2(
                (screenWidth - width * grid.Scale) / 2,
                (screenHeight - height * grid.Scale) / 2);
            _screen.texture = _target;
            _output.SetActive(true);
            SnapPosition();
        }

        private static int Even(int value)
        {
            return value + (value & 1);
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

        // 화면의 한 점(픽셀)에서 방 안으로 뻗는 선
        public Ray ScreenRay(Vector2 screenPoint)
        {
            RectTransform rect = _screen.rectTransform;
            Vector2 at = screenPoint - rect.anchoredPosition;
            return RoomCamera.ViewportPointToRay(new Vector3(at.x / rect.sizeDelta.x, at.y / rect.sizeDelta.y, 0f));
        }

        // 방 안의 한 점이 화면에서 보이는 자리(픽셀)
        public Vector2 ScreenPoint(Vector3 position)
        {
            RectTransform rect = _screen.rectTransform;
            return rect.anchoredPosition + Vector2.Scale(RoomCamera.WorldToViewportPoint(position), rect.sizeDelta);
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
