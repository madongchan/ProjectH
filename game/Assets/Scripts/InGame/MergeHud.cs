using System;
using Hamster.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hamster.Game
{
    // 점수, 다음 동전, 게임오버 창, 판을 그만둘지 묻는 창
    public sealed class MergeHud : MonoBehaviour
    {
        // long의 가장 큰 값에 쉼표를 더한 것보다 길다
        public const int MoneyLength = 32;

        // 판을 끝낸 손짓이 곧바로 버튼을 누르지 않게 늦게 보여 준다
        private const float ButtonDelay = 0.6f;

        private const float BarWidth = 1040f;
        private const float BarHeight = 250f;
        private const float RowHeight = 96f;

        // 자리에 두 줄 표시가 이 크기로도 안 들어가면 한 줄 표시를 쓴다
        private const float MinTwoLineScale = 0.6f;

        // 자리가 모자라도 이보다 줄이지 않고, 안전 영역 밖으로 올리지 않는다
        private const float MinBarScale = 0.4f;

        // 한 줄 표시는 가장 빠듯한 자리(MergeSceneBoot의 MinHudRoom)에도 들어가게 더 줄일 수 있다
        private const float MinRowScale = 0.25f;

        [SerializeField] private MergeBoard _board;
        [SerializeField] private MergeConfigAsset _config;
        [SerializeField] private Camera _camera;
        [SerializeField] private RectTransform _safe;
        [SerializeField] private RectTransform _header;
        [SerializeField] private RectTransform _bar;
        [SerializeField] private TMP_Text _money;
        [SerializeField] private Image _next;

        // 짧은 화면에서 쓰는 한 줄 표시
        [SerializeField] private RectTransform _row;
        [SerializeField] private TMP_Text _rowMoney;
        [SerializeField] private Image _rowNext;
        [SerializeField] private GameObject _dim;
        [SerializeField] private GameObject _window;
        [SerializeField] private TMP_Text _windowMoney;
        [SerializeField] private Button _again;
        [SerializeField] private Button _goHome;

        // 두 줄 표시와 한 줄 표시에 하나씩 있는 집 버튼
        [SerializeField] private Button _home;
        [SerializeField] private Button _rowHome;
        [SerializeField] private GameObject _question;
        [SerializeField] private Button _stay;
        [SerializeField] private Button _leave;

        // 비어 있으면 TextMeshPro의 기본 글꼴을 쓴다
        [SerializeField] private TMP_FontAsset _font;

        private readonly char[] _buffer = new char[MoneyLength];
        private Action<long> _onEarned;
        private MergeRun _run;
        private bool _moneyDirty;
        private int _nextTier;
        private float _buttonWait;

        public event Action RestartPressed;
        public event Action HomePressed;
        public event Action StayPressed;
        public event Action LeavePressed;

        public TMP_Text Money => _row.gameObject.activeSelf ? _rowMoney : _money;
        public TMP_Text WindowMoney => _windowMoney;
        public Button Again => _again;
        public Button Home => _home;
        public Button GoHome => _goHome;
        public Button StayButton => _stay;
        public Button LeaveButton => _leave;
        public bool IsGameOverShown => _window.activeSelf;
        public bool IsQuestionShown => _question.activeSelf;

        private void Awake()
        {
            _onEarned = _ => _moneyDirty = true;
            _again.onClick.AddListener(() => RestartPressed?.Invoke());
            _goHome.onClick.AddListener(() => HomePressed?.Invoke());
            _home.onClick.AddListener(() => HomePressed?.Invoke());
            _rowHome.onClick.AddListener(() => HomePressed?.Invoke());
            _stay.onClick.AddListener(() => StayPressed?.Invoke());
            _leave.onClick.AddListener(() => LeavePressed?.Invoke());
            if (_font != null)
            {
                foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
                {
                    text.font = _font;
                }
            }
        }

        private void OnDestroy()
        {
            if (_run != null)
            {
                _run.EarnedChanged -= _onEarned;
            }
        }

        public void Show(MergeRun run)
        {
            if (_run != null)
            {
                _run.EarnedChanged -= _onEarned;
            }

            _run = run;
            _run.EarnedChanged += _onEarned;
            _moneyDirty = true;
            _nextTier = -1;
            _window.SetActive(false);
            ShowLeaveQuestion(false);
        }

        public void ShowLeaveQuestion(bool shown)
        {
            _dim.SetActive(shown);
            _question.SetActive(shown);
        }

        public void ShowGameOver()
        {
            _dim.SetActive(true);
            _window.SetActive(true);
            _again.gameObject.SetActive(false);
            _goHome.gameObject.SetActive(false);
            _buttonWait = ButtonDelay;
            _moneyDirty = true;
        }

        // 뒤에서부터 채우고 시작 자리를 돌려준다. 문자열을 만들지 않는다
        public static int WriteMoney(long value, char[] buffer)
        {
            // 점수는 0보다 작을 수 없다. 잘못 들어온 값이 깨진 글자가 되지 않게 한다
            value = Math.Max(0L, value);
            int at = buffer.Length;
            int digits = 0;
            do
            {
                if (digits > 0 && digits % 3 == 0)
                {
                    buffer[--at] = ',';
                }

                buffer[--at] = (char)('0' + value % 10);
                value /= 10;
                digits++;
            }
            while (value > 0);

            return at;
        }

        private void LateUpdate()
        {
            Refresh();
            if (_window.activeSelf && !_again.gameObject.activeSelf)
            {
                // 앱이 멈췄다 돌아온 긴 프레임에 바로 나타나지 않게 자른다
                _buttonWait -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (_buttonWait <= 0f)
                {
                    _again.gameObject.SetActive(true);
                    _goHome.gameObject.SetActive(true);
                }
            }
        }

        // 바뀐 것만 고친다
        public void Refresh()
        {
            Place();
            if (_run == null)
            {
                return;
            }

            if (_moneyDirty)
            {
                _moneyDirty = false;
                int start = WriteMoney(_run.Earned, _buffer);
                _money.SetCharArray(_buffer, start, _buffer.Length - start);
                _rowMoney.SetCharArray(_buffer, start, _buffer.Length - start);
                _windowMoney.SetCharArray(_buffer, start, _buffer.Length - start);
            }

            if (_run.NextTier != _nextTier)
            {
                _nextTier = _run.NextTier;
                _next.sprite = _config.SpriteOf(_nextTier);
                _rowNext.sprite = _next.sprite;
            }
        }

        // 떨어뜨리는 자리와 안전 영역 윗변 사이의 가운데에 둔다. 화면이 길면 조금 키운다
        private void Place()
        {
            float drop = _camera.WorldToViewportPoint(new Vector3(0f, _board.DropTop, 0f)).y;
            float highest = 1f - MinRowScale * RowHeight / Mathf.Max(1f, _safe.rect.height);
            var bottom = new Vector2(0f, Mathf.Min(highest, Mathf.InverseLerp(_safe.anchorMin.y, _safe.anchorMax.y, drop)));
            if (_header.anchorMin != bottom)
            {
                _header.anchorMin = bottom;
            }

            Rect room = _header.rect;
            bool oneLine = room.height < MinTwoLineScale * BarHeight;
            // 게임오버 창에는 같은 점수가 크게 나온다
            bool shown = !_window.activeSelf;
            _bar.gameObject.SetActive(shown && !oneLine);
            _row.gameObject.SetActive(shown && oneLine);

            RectTransform bar = oneLine ? _row : _bar;
            float scale = Mathf.Min(1.15f, Mathf.Min(room.height / (oneLine ? RowHeight : BarHeight), room.width / BarWidth));
            scale = Mathf.Max(scale, oneLine ? MinRowScale : MinBarScale);
            if (!Mathf.Approximately(bar.localScale.x, scale))
            {
                bar.localScale = new Vector3(scale, scale, 1f);
            }
        }
    }
}
