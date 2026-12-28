using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Timeline;

namespace UnityEditor.Timeline.Analytics
{
    class TimelineSceneInfo
    {
        public Dictionary<string, int> trackCount = new Dictionary<string, int>
        {
            {"ActivationTrack", 0},
            {"AnimationTrack", 0},
            {"AudioTrack", 0},
            {"ControlTrack", 0},
            {"PlayableTrack", 0},
            {"UserType", 0},
            {"Other", 0}
        };

        public Dictionary<string, int> userTrackTypesCount = new Dictionary<string, int>();
        public HashSet<TimelineAsset> uniqueDirectors = new HashSet<TimelineAsset>();
        public int numTracks = 0;
        public int minDuration = int.MaxValue;
        public int maxDuration = int.MinValue;
        public int minNumTracks = int.MaxValue;
        public int maxNumTracks = int.MinValue;
        public int numRecorded = 0;
    }

    [Serializable]
    struct TrackInfo
    {
        public string name;
        public double percent;
    }

    [Serializable]
    class TimelineEventInfo
    {
        public int num_timelines;
        public int min_duration, max_duration;
        public int min_num_tracks, max_num_tracks;
        public double recorded_percent;
        public List<TrackInfo> track_info = new List<TrackInfo>();
        public string most_popular_user_track = string.Empty;

        public TimelineEventInfo(TimelineSceneInfo sceneInfo)
        {
            num_timelines = sceneInfo.uniqueDirectors.Count;
            min_duration = sceneInfo.minDuration;
            max_duration = sceneInfo.maxDuration;
            min_num_tracks = sceneInfo.minNumTracks;
            max_num_tracks = sceneInfo.maxNumTracks;
            recorded_percent = Math.Round(100.0 * sceneInfo.numRecorded / sceneInfo.numTracks, 1);

            foreach (KeyValuePair<string, int> kv in sceneInfo.trackCount.Where(x => x.Value > 0))
            {
                track_info.Add(new TrackInfo()
                {
                    name = kv.Key,
                    percent = Math.Round(100.0 * kv.Value / sceneInfo.numTracks, 1)
                });
            }

            if (sceneInfo.userTrackTypesCount.Any())
            {
                most_popular_user_track = sceneInfo.userTrackTypesCount
                    .First(x => x.Value == sceneInfo.userTrackTypesCount.Values.Max()).Key;
            }
        }

        public static bool IsUserType(Type t)
        {
            string nameSpace = t.Namespace;
            return string.IsNullOrEmpty(nameSpace) || !nameSpace.StartsWith("UnityEngine.Timeline");
        }
    }


    static class TimelineAnalytics
    {
        class LocalProgressBar : IDisposable
        {
            float m_AssetCount = 0;

            public LocalProgressBar(int assetCount)
            {
                m_AssetCount = assetCount;
                Update(0);
            }

            public void Update(int currentAsset)
            {
                EditorUtility.DisplayProgressBar("Timeline analytics", "Gathering timeline usage in build report", currentAsset/m_AssetCount);
            }

            public void Dispose()
            {
                EditorUtility.ClearProgressBar();
            }
        }

        class TimelineAnalyticsProcess : IPostprocessBuildWithContext
        {
            public int callbackOrder
            {
                get { return 0; }
            }

            public void OnPostprocessBuild(BuildCallbackContext ctx)
            {
                BuildReport report = ctx.Report;
                if (report == null)
                    return;

                var timelineSceneInfo = new TimelineSceneInfo();
                var allAssets = report.packedAssets;
                using (var progress = new LocalProgressBar(allAssets.Length))
                {
                    for (var index = 0; index < allAssets.Length; index++)
                    {
                        var packedAssets = allAssets[index];
                        foreach (var info in packedAssets.contents)
                        {
                            if (info.type != typeof(MonoBehaviour))
                                continue;

                            if (!typeof(TimelineAsset).IsAssignableFrom(AssetDatabase.GetMainAssetTypeFromGUID(info.sourceAssetGUID)))
                                continue;

                            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(info.sourceAssetPath);
                            if (timeline == null || !timelineSceneInfo.uniqueDirectors.Add(timeline))
                                continue;

                            timelineSceneInfo.numTracks += timeline.flattenedTracks.Count();
                            timelineSceneInfo.minDuration =
                                Math.Min(timelineSceneInfo.minDuration, (int)(timeline.duration * 1000));
                            timelineSceneInfo.maxDuration =
                                Math.Max(timelineSceneInfo.maxDuration, (int)(timeline.duration * 1000));
                            timelineSceneInfo.minNumTracks = Math.Min(timelineSceneInfo.minNumTracks,
                                timeline.flattenedTracks.Count());
                            timelineSceneInfo.maxNumTracks = Math.Max(timelineSceneInfo.maxNumTracks,
                                timeline.flattenedTracks.Count());

                            foreach (var track in timeline.flattenedTracks)
                            {
                                string key = track.GetType().Name;
                                if (timelineSceneInfo.trackCount.ContainsKey(key))
                                {
                                    timelineSceneInfo.trackCount[key]++;
                                }
                                else
                                {
                                    if (TimelineEventInfo.IsUserType(track.GetType()))
                                    {
                                        timelineSceneInfo.trackCount["UserType"]++;
                                        if (timelineSceneInfo.userTrackTypesCount.ContainsKey(key))
                                            timelineSceneInfo.userTrackTypesCount[key]++;
                                        else
                                            timelineSceneInfo.userTrackTypesCount[key] = 1;
                                    }
                                    else
                                        timelineSceneInfo.trackCount["Other"]++;
                                }

                                if (track.clips.Any(x => x.recordable))
                                    timelineSceneInfo.numRecorded++;
                                else
                                {
                                    var animationTrack = track as AnimationTrack;
                                    if (animationTrack != null)
                                    {
                                        if (animationTrack.CanConvertToClipMode())
                                            timelineSceneInfo.numRecorded++;
                                    }
                                }
                            }
                        }

                        progress.Update(index);
                    }
                }

                if (timelineSceneInfo.uniqueDirectors.Count > 0)
                {
                    var timelineEvent = new TimelineEventInfo(timelineSceneInfo);
                    EditorAnalytics.SendEventTimelineInfo(timelineEvent);
                }
            }
        }
    }
}
