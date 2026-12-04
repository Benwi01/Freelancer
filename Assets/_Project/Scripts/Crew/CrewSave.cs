using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// The crew's progress, saved as JSON on the host's PC (the host "owns" the crew save):
    /// money, lifetime earnings, rent, the best star rating on each gig and the flat upgrades bought.
    /// </summary>
    [Serializable]
    public class CrewSave
    {
        public int money;
        public int totalEarned;
        public int gigsDelivered;
        public List<BestEntry> best = new();

        // Rent (see RentRules). Older saves load these as 0, which reads as "week 1, nothing owed".
        public int rentWeek;
        public int gigsThisWeek;
        public int rentOwed;      // unpaid rent carried over from a missed week
        public int rentStrikes;   // 1 = already warned
        public int evictions;
        public bool rentIntroShown;

        // Flat upgrades bought on GigGrabber (FlatUpgrade ids). Kept even through an eviction:
        // the crew takes its stuff along.
        public List<string> upgrades = new();

        [Serializable]
        public class BestEntry
        {
            public string gigId;
            public int stars;
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, "crew-save.json");

        public static CrewSave Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonUtility.FromJson<CrewSave>(File.ReadAllText(FilePath)) ?? new CrewSave();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Freelancer] Couldn't read crew save, starting fresh: {e.Message}");
            }
            return new CrewSave();
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(this, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Freelancer] Couldn't write crew save: {e.Message}");
            }
        }

        public int BestStars(string gigId)
        {
            foreach (var e in best)
                if (e.gigId == gigId) return e.stars;
            return 0;
        }

        public void SetBestStars(string gigId, int stars)
        {
            foreach (var e in best)
                if (e.gigId == gigId) { e.stars = stars; return; }
            best.Add(new BestEntry { gigId = gigId, stars = stars });
        }
    }
}
