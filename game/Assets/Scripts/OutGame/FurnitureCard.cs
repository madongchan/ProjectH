using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hamster.Game
{
    // 가구점의 가구 한 칸
    public sealed class FurnitureCard : MonoBehaviour
    {
        private static readonly Color Usual = new Color32(0x5c, 0x44, 0x33, 0xff);
        private static readonly Color TooExpensive = new Color32(0xc4, 0x4b, 0x3c, 0xff);

        [SerializeField] private Button _button;
        [SerializeField] private Image _icon;
        [SerializeField] private RectTransform _iconRoom;
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _price;

        public Button Button => _button;
        public TMP_Text Price => _price;

        public void SetUp(FurnitureCatalog.Entry entry, Action pressed)
        {
            _name.text = entry.Name;
            _icon.sprite = entry.Icon;
            // 도트가 고르게 보이도록 두 배, 안 들어가면 한 배로만 그린다
            Vector2 size = entry.Icon.rect.size;
            bool fits = size.x * 2f <= _iconRoom.rect.width && size.y * 2f <= _iconRoom.rect.height;
            _icon.rectTransform.sizeDelta = size * (fits ? 2f : 1f);
            _button.onClick.AddListener(() => pressed());
        }

        // 보관함에 있으면 돈을 내지 않고 그것부터 꺼낸다
        public void Show(long price, int stored, bool canPay)
        {
            _price.text = stored > 0
                ? $"보관함에 {stored}개"
                : price.ToString("N0", CultureInfo.InvariantCulture) + "톨";
            _price.color = stored > 0 || canPay ? Usual : TooExpensive;
            _button.interactable = stored > 0 || canPay;
        }
    }
}
