using Hamster.Rules;
using UniCore.Save;
using UniCore.Transition;
using UnityEngine;

namespace Hamster.Game
{
    // 저장을 열어 방을 차리고, 화면의 버튼과 손가락을 규칙에 잇는다
    public sealed class HouseSceneBoot : MonoBehaviour
    {
        [SerializeField] private SaveRunner _runner;
        [SerializeField] private FurnitureCatalog _catalog;
        [SerializeField] private HouseRoom _room;
        [SerializeField] private HousePlacer _placer;
        [SerializeField] private HouseHud _hud;
        [SerializeField] private RoomTouch _touch;
        [SerializeField] private ScreenTransition _cover;

        private PlayerSave _save;
        private FurnitureKind[] _kinds;

        public House House { get; private set; }

        private void Start()
        {
            _save = GameSaves.Open(_runner);
            _kinds = _catalog.ToRules();
            House = new House(_save.Data, _kinds);
            _room.Show(House);
            _hud.SetUp(_catalog);
            _hud.ShowSaveWarning(!_save.CanSave);
            _hud.Refresh(House, _kinds);

            House.Changed += OnHouseChanged;
            _touch.Tapped += OnTapped;
            _touch.Dragged += OnDragged;
            _placer.Moved += _hud.ShowCanPut;
            _hud.Picked += OnPicked;
            _hud.PutPressed += OnPut;
            _hud.PutAwayPressed += OnPutAway;
            _hud.CancelPressed += OnCancel;
            _hud.MergePressed += () => SceneChange.Go(_cover, SceneChange.Merge);
        }

        // 사거나 옮길 때마다 바로 저장한다
        private void OnHouseChanged()
        {
            _hud.ShowSaveWarning(!_save.Write());
            _hud.Refresh(House, _kinds);
        }

        private void OnPicked(int index)
        {
            FurnitureKind kind = _kinds[index];
            OwnedFurniture stored = House.FindStored(kind);
            if (stored != null || House.Money >= kind.Price)
            {
                BeginPlacing(kind, stored);
            }
        }

        private void OnTapped(Vector2 at)
        {
            if (_placer.IsActive)
            {
                return;
            }

            OwnedFurniture item = _room.PickAt(at);
            if (item != null)
            {
                BeginPlacing(House.KindOf(item), item);
            }
        }

        private void BeginPlacing(FurnitureKind kind, OwnedFurniture item)
        {
            _hud.ShowPlacing(kind, item);
            _placer.Begin(House, kind, item);
        }

        private void OnDragged(Vector2 delta)
        {
            if (_placer.IsActive)
            {
                _placer.Drag(delta);
            }
        }

        private void OnPut()
        {
            if (_placer.TryPut())
            {
                _hud.ShowMenu();
            }
        }

        private void OnPutAway()
        {
            _placer.PutAway();
            _hud.ShowMenu();
        }

        private void OnCancel()
        {
            _placer.End();
            _hud.ShowMenu();
        }
    }
}
