using Hamster.Rules;
using UniCore.Layout;
using UnityEngine;

namespace Hamster.Game
{
    // 장면이 열리면 한 판을 시작하고, 화면 크기에 카메라를 맞춘다
    public sealed class MergeSceneBoot : MonoBehaviour
    {
        private const float PixelsPerUnit = 60f;

        // 판 안쪽 8칸과 벽, y = -6.5부터 7까지가 들어가는 크기
        private const int MinWidth = 510;
        private const int MinHeight = 820;

        [SerializeField] private MergeConfigAsset _config;
        [SerializeField] private MergeBoard _board;
        [SerializeField] private Camera _camera;

        private int _width;
        private int _height;

        private void Start()
        {
            Application.targetFrameRate = 60;
            Fit(_camera.pixelWidth, _camera.pixelHeight);
            _board.Begin(new MergeRun(_config.ToRules(), new System.Random()));
        }

        private void Update()
        {
            // 접는 화면을 펴거나 창 크기가 바뀔 수 있다
            if (_camera.pixelWidth != _width || _camera.pixelHeight != _height)
            {
                Fit(_camera.pixelWidth, _camera.pixelHeight);
            }
        }

        // 그림 도트 하나가 화면 픽셀의 정수 배가 된다
        public void Fit(int width, int height)
        {
            _width = width;
            _height = height;
            PixelGrid grid = PixelGrid.Fit(width, height, MinWidth, MinHeight);
            _camera.orthographicSize = height / (2f * grid.Scale * PixelsPerUnit);
        }
    }
}
