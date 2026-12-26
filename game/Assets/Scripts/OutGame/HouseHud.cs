using System;
using System.Globalization;
using Hamster.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hamster.Game
{
    // 하숙집 화면의 돈, 아래 버튼, 가구점 창, 가구를 놓는 동안의 버튼
    public sealed class HouseHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _money;
        [SerializeField] private GameObject _saveWarning;

        [SerializeField] private GameObject _menu;
        [SerializeField] private Button _openShop;
        [SerializeField] private Button _merge;

        [SerializeField] private GameObject _shop;
        [SerializeField] private Button _closeShop;
        [SerializeField] private FurnitureCard _card;

        [SerializeField] private GameObject _placing;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private Button _put;
        [SerializeField] private TMP_Text _putText;
        [SerializeField] private Button _putAway;
        [SerializeField] private Button _cancel;

        private FurnitureCard[] _cards;

        public event Action MergePressed;
        public event Action PutPressed;
        public event Action PutAwayPressed;
        public event Action CancelPressed;

        // 가구 목록의 몇 번째를 골랐는지
        public event Action<int> Picked;

        public TMP_Text Money => _money;
        public Button OpenShopButton => _openShop;
        public Button MergeButton => _merge;
        public Button PutButton => _put;
        public Button PutAwayButton => _putAway;
        public Button CancelButton => _cancel;
        public FurnitureCard[] Cards => _cards;
        public bool IsShopShown => _shop.activeSelf;
        public bool IsPlacingShown => _placing.activeSelf;
        public bool IsSaveWarningShown => _saveWarning.activeSelf;

        private void Awake()
        {
            _openShop.onClick.AddListener(() => _shop.SetActive(true));
            _closeShop.onClick.AddListener(() => _shop.SetActive(false));
            _merge.onClick.AddListener(() => MergePressed?.Invoke());
            _put.onClick.AddListener(() => PutPressed?.Invoke());
            _putAway.onClick.AddListener(() => PutAwayPressed?.Invoke());
            _cancel.onClick.AddListener(() => CancelPressed?.Invoke());
        }

        public void SetUp(FurnitureCatalog catalog)
        {
            _cards = new FurnitureCard[catalog.Entries.Count];
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i] = i == 0 ? _card : Instantiate(_card, _card.transform.parent);
            }
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                _cards[i].SetUp(catalog.Entries[i], () => Picked?.Invoke(index));
            }
            ShowMenu();
        }

        public void ShowSaveWarning(bool shown)
        {
            _saveWarning.SetActive(shown);
        }

        // 돈과 가구점의 값을 지금 상태에 맞춘다
        public void Refresh(House house, FurnitureKind[] kinds)
        {
            _money.text = house.Money.ToString("N0", CultureInfo.InvariantCulture);
            for (int i = 0; i < _cards.Length; i++)
            {
                _cards[i].Show(kinds[i].Price, house.CountStored(kinds[i]), house.Money >= kinds[i].Price);
            }
        }

        public void ShowMenu()
        {
            _shop.SetActive(false);
            _placing.SetActive(false);
            _menu.SetActive(true);
        }

        // item은 이미 가진 가구. 새로 사는 것이면 null
        public void ShowPlacing(FurnitureKind kind, OwnedFurniture item)
        {
            _shop.SetActive(false);
            _menu.SetActive(false);
            _placing.SetActive(true);
            _putText.text = item == null
                ? "사서 놓기 " + kind.Price.ToString("N0", CultureInfo.InvariantCulture) + "톨"
                : "여기에 놓기";
            _putAway.gameObject.SetActive(item != null && item.Surface != Surface.Stored);
        }

        // 끄는 동안 칸이 바뀔 때마다 부른다
        public void ShowCanPut(bool can)
        {
            _hint.text = can ? "끌어서 자리를 골라요" : "초록 칸으로 옮겨요";
            _put.interactable = can;
        }
    }
}
