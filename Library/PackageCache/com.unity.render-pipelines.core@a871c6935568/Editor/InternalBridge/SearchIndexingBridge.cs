using System;
using UnityEditor.Search;

namespace UnityEditor.Rendering
{
    static class SearchIndexingBridge
    {
        public static bool IsDeepIndexingEnabled()
            => SearchIndexingService.IsDeepIndexingEnabled();

        public static bool IsPackageIndexingEnabled()
            => SearchIndexingService.IsPackageIndexingEnabled();

        public static void ChangeIndexingSettings(bool deepIndexing, bool packageIndexing, Action indexingReady)
            => SearchIndexingService.ChangeIndexingSettings(deepIndexing, packageIndexing, indexingReady);

        public static bool DefaultIndexFailedToLoad()
        {
            var state = SearchDatabase.GetDefaultSearchDatabase().LoadingState;
            return state == SearchDatabase.LoadState.Error || state == SearchDatabase.LoadState.Canceled;
        }

        public static bool IsDefaultIndexUpdating()
        {
            var db = SearchDatabase.GetDefaultSearchDatabase();
            return !db.ready || db.updating || db.needsUpdate;
        }
    }
}
