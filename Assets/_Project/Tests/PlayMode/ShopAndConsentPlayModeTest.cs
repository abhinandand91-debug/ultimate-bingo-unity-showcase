using System.Collections;
using System.Linq;
using Bingo.App;
using Bingo.Core;
using Bingo.UI;
using Bingo.UI.Dialogs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bingo.Tests
{
    /// <summary>The shop and the analytics question, through the real screens.</summary>
    public class ShopAndConsentPlayModeTest
    {
        static Button ActiveButton(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy);

        [UnityTest]
        public IEnumerator Shop_BuyingAPack_AsksFirst_ThenAddsTheCharges()
        {
            yield return BootHelper.LoadGameplayThroughBoot();
            Assert.IsNotNull(AppContext.Purchases, "no store service");
            int before = AppContext.Inventory.CountOf(PowerUpId.Freeze);

            ActiveButton("ShopButton").onClick.Invoke();
            yield return new WaitForSeconds(0.7f);
            var shop = Object.FindFirstObjectByType<ShopView>();
            Assert.IsTrue(Object.FindObjectsByType<ShopTileView>(FindObjectsSortMode.None).Count(t => t.gameObject.activeInHierarchy) >= 4,
                "the shop should list its offers");

            // Tile order follows the catalog: the Freeze pack is second.
            var buy = Object.FindObjectsByType<ShopTileView>(FindObjectsSortMode.None)
                .OrderBy(t => t.transform.GetSiblingIndex()).Where(t => t.gameObject.activeInHierarchy).ElementAt(1)
                .GetComponentsInChildren<Button>().First(b => b.name == "Buy");
            buy.onClick.Invoke();
            yield return new WaitForSeconds(1.2f);

            var yes = Object.FindObjectsByType<ConfirmAlert>(FindObjectsSortMode.None).FirstOrDefault(a => a.gameObject.activeInHierarchy);
            Assert.IsNotNull(yes, "the purchase must be confirmed first");
            Assert.AreEqual(before, AppContext.Inventory.CountOf(PowerUpId.Freeze), "nothing is granted before the player confirms");
            yes.GetComponentsInChildren<Button>().First(b => b.name == "Yes").onClick.Invoke();
            yield return new WaitForSeconds(1.2f);

            Assert.AreEqual(before + 5, AppContext.Inventory.CountOf(PowerUpId.Freeze), "the Freeze pack gives 5 Freeze");

            Assert.Greater(shop.GetComponent<CanvasGroup>().alpha, 0.9f, "the shop should be showing");
            shop.GetComponentsInChildren<Button>().First(b => b.name == "Back").onClick.Invoke();
            yield return new WaitForSeconds(0.8f);
            Assert.Less(shop.GetComponent<CanvasGroup>().alpha, 0.1f, "BACK should leave the shop");
            Assert.Greater(Object.FindFirstObjectByType<MenuView>().GetComponent<CanvasGroup>().alpha, 0.9f, "and show the menu again");
        }

        // Only when BINGO_SHOT_DIR is set: a picture of what the player sees.
        static void SaveScreenshot(string name)
        {
            string dir = System.Environment.GetEnvironmentVariable("BINGO_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) return;
            System.IO.Directory.CreateDirectory(dir);

            var cam = Camera.main;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 5f; }
            var rt = new RenderTexture(1080, 1920, 24);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        }

        [UnityTest]
        public IEnumerator FirstLaunch_AsksAboutAnalytics_Once()
        {
            yield return BootHelper.LoadGameplayThroughBoot(askForConsent: true);
            yield return new WaitForSeconds(1.2f);

            Assert.AreEqual(ConsentState.Unknown, AppContext.Consent.State);
            var alert = Object.FindObjectsByType<ConfirmAlert>(FindObjectsSortMode.None).FirstOrDefault(a => a.gameObject.activeInHierarchy);
            Assert.IsNotNull(alert, "the analytics question should be on screen");

            SaveScreenshot("consent_alert");

            alert.GetComponentsInChildren<Button>().First(b => b.name == "No").onClick.Invoke();
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(ConsentState.Denied, AppContext.Consent.State);

            PlayerPrefs.SetInt("bingo.analyticsConsent", 2);
        }
    }
}
