using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Hamster.Game
{
    // 버튼 뒤에 깔린 투명한 판. 방을 짧게 누른 것과 끄는 것을 알린다
    public sealed class RoomTouch : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler
    {
        // 이보다 적게 움직이면 끈 것이 아니라 누른 것이다
        private const float TapInches = 0.08f;

        private int _finger;

        // 화면 픽셀 자리
        public event Action<Vector2> Tapped;

        // 지난번보다 움직인 화면 픽셀
        public event Action<Vector2> Dragged;

        // 기본값 10픽셀은 촘촘한 폰 화면에서 1mm도 안 돼 살짝 떨린 손가락도 끈 것이 된다
        private void Start()
        {
            EventSystem events = EventSystem.current;
            events.pixelDragThreshold = Mathf.Max(events.pixelDragThreshold, Mathf.RoundToInt(Screen.dpi * TapInches));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging)
            {
                Tapped?.Invoke(eventData.position);
            }
        }

        // 두 손가락이 함께 끌면 나중 손가락만 따라간다
        public void OnBeginDrag(PointerEventData eventData)
        {
            _finger = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == _finger)
            {
                Dragged?.Invoke(eventData.delta);
            }
        }
    }
}
