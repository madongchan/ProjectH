namespace Hamster.Rules
{
    // 가구 한 종류. Width는 벽을 따라가는 칸, Depth는 바닥에서는 앞뒤, 벽에서는 위아래 칸
    public sealed class FurnitureKind
    {
        public FurnitureKind(string id, long price, bool onWall, int width, int depth)
        {
            Id = id;
            Price = price;
            OnWall = onWall;
            Width = width;
            Depth = depth;
        }

        public string Id { get; }
        public long Price { get; }
        public bool OnWall { get; }
        public int Width { get; }
        public int Depth { get; }
    }
}
