namespace SaveSystem
{
    public static class BuildingSaveService
    {
        public static bool IsBuilt(string buildingId)
        {
            return SaveManager.Instance.Data.BuiltBuildingIds.Contains(buildingId);
        }

        public static void MarkBuilt(string buildingId)
        {
            var ids = SaveManager.Instance.Data.BuiltBuildingIds;
            if (ids.Contains(buildingId))
                return;

            ids.Add(buildingId);
            SaveManager.Instance.Save();
        }
    }
}