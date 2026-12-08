using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>Main menu "Grafika" page and its "Efekty obrazu" sub page (<see cref="GraphicsSettingsUi"/>).</summary>
    public partial class MainMenu
    {
        private RectTransform _graphicsFx;

        private RectTransform BuildGraphics(Transform parent)
        {
            var page = Page(parent, "Graphics");
            page.offsetMax = new Vector2(0, 40);
            UiKit.Label("T", page, "Grafika", 26).Height(50);
            GraphicsSettingsUi.Build(page, () => Show(_graphicsFx));
            UiKit.Button("Back", page, "Wróć", () => { Prefs.Save(); Show(_options); }, 34).Height(56);
            _graphicsFx = BuildGraphicsFx(parent, page);
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-testgfxmenu");
            if (i >= 0 && i + 1 < args.Length) StartCoroutine(GfxMenuShot(page, args[i + 1]));
            return page;
        }

        private RectTransform BuildGraphicsFx(Transform parent, RectTransform graphics)
        {
            var page = Page(parent, "GraphicsFx");
            page.offsetMax = new Vector2(0, 40);
            UiKit.Label("T", page, "Grafika: efekty obrazu", 26).Height(50);
            GraphicsSettingsUi.BuildEffects(page);
            UiKit.Button("Back", page, "Wróć", () => { Prefs.Save(); Show(graphics); }, 34).Height(56);
            page.gameObject.SetActive(false);
            return page;
        }

        /// <summary>Test switch -testgfxmenu &lt;dir&gt;: opens the "Grafika" page and its effects page and takes screenshots.</summary>
        private System.Collections.IEnumerator GfxMenuShot(RectTransform page, string dir)
        {
            yield return new WaitForSeconds(3f);
            Show(page);
            yield return new WaitForSeconds(1.5f);
            System.IO.Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "menu_grafika.png"));
            yield return new WaitForSeconds(0.5f);
            Show(_graphicsFx);
            yield return new WaitForSeconds(1.5f);
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "menu_grafika_efekty.png"));
            yield return new WaitForSeconds(0.5f);
            Debug.Log("[GfxMenu] screenshot taken");
        }
    }
}
