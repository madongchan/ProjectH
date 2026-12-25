using UnityEngine;

namespace Hamster.Game
{
    // 부모가 서 있는 자리에 그림을 세우고, 그림의 도트가 화면 픽셀에 딱 맞게 조금 민다
    [RequireComponent(typeof(SpriteRenderer))]
    [DefaultExecutionOrder(100)]
    public sealed class BillboardSprite : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        public void Place()
        {
            Transform view = _camera.transform;
            Vector3 angles = view.eulerAngles;
            float cos = Mathf.Cos(angles.x * Mathf.Deg2Rad);
            transform.rotation = Quaternion.Euler(0f, angles.y, 0f);
            // 내려다보는 만큼 세로로 늘려야 화면에서 1:1이 된다
            transform.localScale = new Vector3(1f, 1f / cos, 1f);

            Sprite sprite = GetComponent<SpriteRenderer>().sprite;
            Vector3 feet = transform.parent.position;
            Vector3 offset = feet - view.position;
            float ppu = PixelRoomCamera.PixelsPerUnit;
            RenderTexture target = _camera.targetTexture;
            float width = target != null ? target.width : _camera.pixelWidth;
            float height = target != null ? target.height : _camera.pixelHeight;
            float left = Vector3.Dot(offset, view.right) * ppu + width * 0.5f - sprite.pivot.x;
            float bottom = Vector3.Dot(offset, view.up) * ppu + height * 0.5f - sprite.pivot.y;

            feet += view.right * ((Mathf.Round(left) - left) / ppu);
            feet.y += (Mathf.Round(bottom) - bottom) / ppu / cos;
            transform.position = feet;
        }

        private void LateUpdate()
        {
            Place();
        }
    }
}
