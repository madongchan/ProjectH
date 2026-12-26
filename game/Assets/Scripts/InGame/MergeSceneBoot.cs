using Hamster.Rules;
using UniCore.Save;
using UniCore.Transition;
using UnityEngine;

namespace Hamster.Game
{
    // 장면이 열리면 한 판을 시작하고, 번 돈을 저장에 더하고, 화면 크기에 카메라를 맞춘다
    public sealed class MergeSceneBoot : MonoBehaviour
    {
        private const float PixelsPerUnit = 60f;

        // 판 안쪽 8칸과 벽이 들어가는 너비(도트)
        private const int MinWidth = 510;

        // 바닥 윗변의 자리와 긴 화면에서의 카메라 높이
        private const float FloorTop = -6f;
        private const float UsualCameraY = 0.25f;

        // 아래 높이들은 도트. 두 줄과 한 줄 점수 표시가 들어갈 자리, 바닥 띠의 얇은 높이와 가장 얇은 높이
        private const int HudRoom = 106;
        private const int MinHudRoom = 24;
        private const int ThinFloor = 16;
        private const int MinFloor = 6;

        [SerializeField] private MergeConfigAsset _config;
        [SerializeField] private MergeBoard _board;
        [SerializeField] private Camera _camera;
        [SerializeField] private DropInput _input;
        [SerializeField] private MergeHud _hud;
        [SerializeField] private SaveRunner _runner;
        [SerializeField] private ScreenTransition _cover;

        private int _width;
        private int _height;
        private Rect _safeArea;
        private PlayerSave _save;
        private MergeRun _run;

        // 이번 판에서 이미 저장에 더한 돈
        private long _banked;

        private void Awake()
        {
            _save = GameSaves.Open(_runner);
            _board.LineCrossed += EndRun;
            _hud.RestartPressed += Restart;
            _hud.HomePressed += AskToLeave;
            _hud.StayPressed += Stay;
            _hud.LeavePressed += Leave;
        }

        private void Start()
        {
            Refit();
            Begin(NewRun());
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        public void Begin(MergeRun run)
        {
            if (_run != null)
            {
                _run.EarnedChanged -= Bank;
            }

            _run = run;
            _run.EarnedChanged += Bank;
            _banked = run.Earned;
            _board.Begin(run);
            _input.enabled = true;
            _hud.Show(run);
        }

        // 끝난 판에서만 새로 시작한다. 버튼이 두 번 눌려도 새 판은 그대로다
        public void Restart()
        {
            if (_board.IsOver)
            {
                Begin(NewRun());
            }
        }

        private MergeRun NewRun()
        {
            return new MergeRun(_config.ToRules(), new System.Random());
        }

        private void EndRun()
        {
            _input.enabled = false;
            _hud.ShowGameOver();
            _save.Write();
        }

        private void Bank(long earned)
        {
            _save.Data.Earn(earned - _banked);
            _banked = earned;
            // 판 도중에 앱이 꺼져도 그때까지 번 돈은 남는다
            _save.MarkDirty();
        }

        // 묻는 동안 동전이 움직이면 그사이에 판이 끝날 수 있어 멈춘다
        private void AskToLeave()
        {
            if (_board.IsOver)
            {
                Leave();
                return;
            }

            _input.enabled = false;
            Time.timeScale = 0f;
            _hud.ShowLeaveQuestion(true);
        }

        private void Stay()
        {
            _hud.ShowLeaveQuestion(false);
            Time.timeScale = 1f;
            _input.enabled = true;
        }

        private void Leave()
        {
            _save.Write();
            SceneChange.Go(_cover, SceneChange.House);
        }

        private void Update()
        {
            // 접는 화면을 펴거나 창 크기가 바뀔 수 있다
            if (_camera.pixelWidth != _width || _camera.pixelHeight != _height || Screen.safeArea != _safeArea)
            {
                Refit();
            }
        }

        private void Refit()
        {
            _safeArea = Screen.safeArea;
            float top = Mathf.Clamp01(1f - _safeArea.yMax / Screen.height);
            float bottom = Mathf.Clamp01(_safeArea.yMin / Screen.height);
            int height = _camera.pixelHeight;
            Fit(_camera.pixelWidth, height, Mathf.RoundToInt(top * height), Mathf.RoundToInt(bottom * height));
        }

        // 그림 도트 하나가 화면 픽셀의 정수 배가 된다. 배율, 카메라 높이, 점수 표시 자리를 여기서만 정한다
        // topInset과 bottomInset은 노치와 시스템 막대처럼 못 쓰는 픽셀
        // 자리가 모자라면 바닥 띠를 먼저 줄이고, 다음에 표시를 한 줄로(MergeHud) 줄이고, 마지막에 배율을 낮춘다
        public void Fit(int width, int height, int topInset = 0, int bottomInset = 0)
        {
            _width = width;
            _height = height;
            // 바닥 윗변에서 가장 큰 떨어뜨릴 동전 윗변까지(도트)
            float board = (_board.DropTop - FloorTop) * PixelsPerUnit;
            int scale = Mathf.Max(1, width / MinWidth);
            while (scale > 1 &&
                height - topInset - Mathf.Max(bottomInset, MinFloor * scale) < (board + MinHudRoom) * scale)
            {
                scale--;
            }

            // floor는 화면 아랫변에서 바닥 윗변까지의 픽셀. 남는 높이를 바닥과 표시가 나눈다
            float free = height - topInset - board * scale;
            float usual = height * 0.5f - (UsualCameraY - FloorTop) * PixelsPerUnit * scale;
            float floor = Mathf.Max(Mathf.Min(usual, free - HudRoom * scale), ThinFloor * scale,
                bottomInset + MinFloor * scale);
            // 그림 도트가 화면 픽셀에 맞게 정수로 내린다
            floor = Mathf.Floor(Mathf.Min(floor, Mathf.Max(bottomInset, MinFloor * scale, free - MinHudRoom * scale)));

            float half = height / (2f * scale * PixelsPerUnit);
            _camera.orthographicSize = half;
            Vector3 at = _camera.transform.position;
            // 홀수 너비는 화면 가운데가 반 픽셀에 걸린다
            at.x = width % 2 * 0.5f / (scale * PixelsPerUnit);
            at.y = FloorTop + half - floor / (scale * PixelsPerUnit);
            _camera.transform.position = at;
        }
    }
}
