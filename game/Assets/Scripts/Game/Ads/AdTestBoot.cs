using UniCore.Ads;
using UnityEngine;
using UnityEngine.UI;

namespace Hamster.Game.Ads
{
    public sealed class AdTestBoot : MonoBehaviour
    {
        private const string NoAdMessage = "지금은 광고가 없어요";
        private const string ReadyMessage = "광고를 볼 수 있어요";

        [SerializeField] private AdMobRewardedAd _ad;
        [SerializeField] private Button _button;
        [SerializeField] private Text _result;

        private string _lastResult = string.Empty;
        private bool _shownReady;
        private bool _dirty = true;

        private void Start()
        {
            _button.onClick.AddListener(Show);
        }

        private void Update()
        {
            bool ready = _ad.IsReady;

            // 글자를 만들면 할당이 생겨 바뀐 때만 다시 쓴다
            if (!_dirty && ready == _shownReady)
            {
                return;
            }

            _shownReady = ready;
            _dirty = false;
            _button.interactable = ready;

            // 결과를 읽을 수 있게 마지막 결과를 상태 위에 남긴다
            _result.text = _lastResult + (ready ? ReadyMessage : NoAdMessage);
        }

        private void OnApplicationPause(bool paused)
        {
            // 다시 부르기를 다 써 버렸어도 앱으로 돌아오면 한 번 더 시작한다
            if (!paused)
            {
                _ad.Load();
            }
        }

        private void Show()
        {
            _ad.TryShow(OnSettled);
        }

        private void OnSettled(AdOutcome outcome)
        {
            Debug.Log($"Rewarded ad settled: {outcome}");
            _lastResult = $"{outcome}\n";
            _dirty = true;
        }
    }
}
