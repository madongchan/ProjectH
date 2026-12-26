using System;
using System.Collections.Generic;

namespace Hamster.Rules
{
    // 저장 파일에 그대로 적히는 값. 이름을 바꾸면 옛 저장을 읽지 못한다
    [Serializable]
    public sealed class GameSave
    {
        public long Money;
        public List<OwnedFurniture> Furniture = new List<OwnedFurniture>();

        public void Earn(long amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Money = amount > long.MaxValue - Money ? long.MaxValue : Money + amount;
        }

        public static bool IsValid(GameSave save)
        {
            return save.Money >= 0 && save.Furniture != null;
        }
    }

    [Serializable]
    public sealed class OwnedFurniture
    {
        public string Kind;
        public Surface Surface;
        public int Col;
        public int Row;
    }

    // 숫자로 저장되므로 순서를 바꾸지 않는다
    public enum Surface
    {
        Stored,
        Floor,
        LeftWall,
        RightWall,
    }
}
