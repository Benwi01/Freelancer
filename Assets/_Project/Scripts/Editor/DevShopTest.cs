using System.IO;
using System.Reflection;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// Shops for the flat on a local host with $1000: opens the GigGrabber shop tab, buys the TV and
    /// the velvet sofa, then tries to buy the TV again and a bed it can't afford (both must fail),
    /// sells the TV back for half price and tries to sell the bed it doesn't own.
    /// Logs money and ownership at each step, saves screenshots to Temp/shop-*.png, then puts the
    /// real crew save back.
    /// </summary>
    [InitializeOnLoad]
    static class DevShopTest
    {
        const string Key = "Freelancer.ShopTest.Stage";
        static double s_StartedAt;

        static DevShopTest() => EditorApplication.update += Tick;

        static string Backup => CrewSave.FilePath + ".shop-test-backup";

        [MenuItem("Freelancer/Setup/Dev/Test Flat Shop (local host)", priority = 110)]
        static void Run()
        {
            if (EditorApplication.isPlaying) return;
            if (File.Exists(CrewSave.FilePath)) File.Copy(CrewSave.FilePath, Backup, true);
            var save = CrewSave.Load();
            save.money = 1000;
            save.rentIntroShown = true;
            save.upgrades.Clear();
            save.Save();
            EditorSceneManager.OpenScene(SetupUtil.MenuScenePath);
            SessionState.SetInt(Key, 1);
            EditorApplication.isPlaying = true;
        }

        static double T => EditorApplication.timeSinceStartup - s_StartedAt;
        static void Next(int stage) => SessionState.SetInt(Key, stage);
        static FlatUpgrade U(string id) => FlatUpgradeCatalog.All[FlatUpgradeCatalog.IndexOf(id)];

        static void Tick()
        {
            int stage = SessionState.GetInt(Key, 0);
            if (stage == 0 || !EditorApplication.isPlaying) return;
            var crew = CrewState.Current;

            switch (stage)
            {
                case 1 when SessionManager.Instance != null && Time.realtimeSinceStartup > 1f:
                    SessionManager.Instance.HostLocal();
                    s_StartedAt = EditorApplication.timeSinceStartup;
                    Next(2);
                    break;
                case 2 when T > 5 && crew != null && GigComputerUI.Instance != null:
                    Log("start");
                    GigComputerUI.Instance.Open();
                    typeof(GigComputerUI).GetMethod("ShowShop", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.Invoke(GigComputerUI.Instance, new object[] { true });
                    Next(3);
                    break;
                case 3 when T > 6:
                    ScreenCapture.CaptureScreenshot("Temp/shop-before.png");
                    crew.RequestBuy(U("tv"));
                    crew.RequestBuy(U("comfy-couch"));
                    Next(4);
                    break;
                case 4 when T > 7:
                    Log("bought tv + couch (expect money 300)");
                    crew.RequestBuy(U("tv"));  // already owned
                    crew.RequestBuy(U("bed")); // $380, can't afford
                    Next(5);
                    break;
                case 5 when T > 8:
                    Log("after tv again + bed (expect money 300, no bed)");
                    // Select the sofa and press Sell once: the button should ask "Sure?" and not sell yet.
                    var shop = typeof(GigComputerUI).GetField("m_Shop", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.GetValue(GigComputerUI.Instance);
                    typeof(FlatShopPage).GetMethod("Select", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(shop, new object[] { U("comfy-couch") });
                    typeof(FlatShopPage).GetMethod("OnButton", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(shop, null);
                    ScreenCapture.CaptureScreenshot("Temp/shop-after.png");
                    crew.RequestSell(U("tv"));  // back for $110
                    crew.RequestSell(U("bed")); // not owned: nothing happens
                    Next(6);
                    break;
                case 6 when T > 9:
                    Log("sold tv, tried selling bed (expect money 410, owned comfy-couch)");
                    GigComputerUI.Instance.Close();
                    Place(new Vector3(0.8f, 0.05f, 1.6f), 225f, 12f); // looking at the lounge
                    Next(7);
                    break;
                case 7 when T > 10.5:
                    ScreenCapture.CaptureScreenshot("Temp/shop-flat.png");
                    Next(8);
                    break;
                case 8 when T > 11.5:
                    var save = CrewSave.Load();
                    Debug.Log($"[Freelancer] SHOP TEST saved: money={save.money} upgrades=[{string.Join(",", save.upgrades)}]");
                    Next(0);
                    EditorApplication.isPlaying = false;
                    if (File.Exists(Backup))
                    {
                        File.Copy(Backup, CrewSave.FilePath, true);
                        File.Delete(Backup);
                    }
                    Debug.Log("[Freelancer] SHOP TEST done, crew save restored.");
                    break;
            }
        }

        static void Log(string label)
        {
            var c = CrewState.Current;
            var owned = new System.Collections.Generic.List<string>();
            foreach (var u in FlatUpgradeCatalog.All)
                if (c.Owns(u)) owned.Add(u.Id);
            Debug.Log($"[Freelancer] SHOP TEST {label}: money={c.Money} owned=[{string.Join(",", owned)}]");
        }

        /// <summary>Move the host's player and point the camera.</summary>
        static void Place(Vector3 pos, float yaw, float pitch)
        {
            if (!PlayerMotor.ByClientId.TryGetValue(NetworkManager.ServerClientId, out var me)) return;
            me.Teleport(pos);
            me.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            typeof(PlayerMotor).GetField("m_LocalPitch", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(me, pitch);
        }
    }
}
