using Loot;

namespace Buildings
{
    public static class LootNames
    {
        public static string Get(LootType type)
        {
            switch (type)
            {
                case LootType.Wood:
                    return "Дерево";
                case LootType.Stone:
                    return "Камень";
                case LootType.Crystal:
                    return "Кристалл";
                case LootType.Gold:
                    return "Золото";
                case LootType.Iron:
                    return "Железо";
                case LootType.Coins:
                    return "Монеты";
                case LootType.Coin:
                    return "Монета";
                case LootType.Bamboo:
                    return "Бамбук";
                case LootType.Birch:
                    return "Берёзовая древесина";
                case LootType.Amber:
                    return "Янтарь";
                case LootType.Palm:
                    return "Пальмовая древесина";
                case LootType.Spruce:
                    return "Ель";
                default:
                    return type.ToString();
            }
        }
    }
}
