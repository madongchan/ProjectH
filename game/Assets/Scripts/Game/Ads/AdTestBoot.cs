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

        private void Start()
        {
            _button.onClick.AddListener(Show);
        }

        private void Update()
        {
            bool ready = _ad.IsReady;
            _button.interactable = ready;

            // 결과를 읽을 수 있게 마지막 결과를 상태 위에 남긴다
            _result.text = _lastResult + (ready ? ReadyMessage : NoAdMessage);
        }

        private void Show()
        {
            _ad.TryShow(OnSettled);
        }

        private void OnSettled(AdOutcome outcome)
        {
            Debug.Log($"Rewarded ad settled: {outcome}");
            _lastResult = $"{outcome}\n";
        }
    }
}
