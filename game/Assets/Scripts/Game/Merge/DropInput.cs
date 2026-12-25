using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Hamster.Game
{
    // 첫 번째 손가락만 따라간다. 손을 떼면 그 자리에 떨어뜨린다
    public sealed class DropInput : MonoBehaviour
    {
        private const int None = -1;

        [SerializeField] private MergeBoard _board;
        [SerializeField] private Camera _camera;

        private readonly List<RaycastResult> _hits = new List<RaycastResult>(8);
        private PointerEventData _pointer;
        private int _finger = None;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR || UNITY_STANDALONE
            // 컴퓨터에서는 마우스를 손가락으로 친다
            TouchSimulation.Enable();
#endif
        }

        private void OnDisable()
        {
            _finger = None;
#if UNITY_EDITOR || UNITY_STANDALONE
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        // 누른 채 전화가 오거나 앱이 뒤로 가면 떨어뜨리지 않는다
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _finger = None;
            }
        }

        private void Update()
        {
            var touches = Touch.activeTouches;
            for (int i = 0; i < touches.Count; i++)
            {
                Touch touch = touches[i];
                Vector2 at = touch.screenPosition;
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        FingerDown(touch.touchId, at, IsOverUi(at));
                        break;
                    case TouchPhase.Ended:
                        FingerUp(touch.touchId, at, IsOverUi(at));
                        break;
                    case TouchPhase.Canceled:
                        FingerCancel(touch.touchId);
                        break;
                }
            }
        }

        public void FingerDown(int id, Vector2 screenPosition, bool overUi)
        {
            if (_finger == None && !overUi)
            {
                _finger = id;
            }
        }

        public void FingerUp(int id, Vector2 screenPosition, bool overUi)
        {
            if (id != _finger)
            {
                return;
            }

            _finger = None;
            // 버튼까지 끌고 가서 떼면 그만둔 것으로 본다
            if (!overUi)
            {
                _board.TryDrop(_camera.ScreenToWorldPoint(screenPosition).x);
            }
        }

        public void FingerCancel(int id)
        {
            if (id == _finger)
            {
                _finger = None;
            }
        }

        private bool IsOverUi(Vector2 screenPosition)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return false;
            }

            _pointer ??= new PointerEventData(events);
            _pointer.position = screenPosition;
            _hits.Clear();
            events.RaycastAll(_pointer, _hits);
            return _hits.Count > 0;
        }
    }
}
