using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CoffeeCorner
{
    /// <summary>
    /// Layar penutup (fade) yang tetap ada saat pindah scene. Dibuat otomatis saat pertama dipakai
    /// (DontDestroyOnLoad), jadi tidak perlu dipasang di scene.
    /// Alur: layar menggelap → beforeLoad() → muat scene → layar menerang kembali.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        private static ScreenFader _instance;
        private Image _image;

        /// <summary>True selama transisi berlangsung.</summary>
        public static bool IsBusy { get; private set; }

        // Reset saat Play dimulai (aman walau "Enter Play Mode Options" mematikan reload domain).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            IsBusy = false;
        }

        public static void FadeAndLoad(string sceneName, float duration, Color color, Action beforeLoad = null)
        {
            if (IsBusy) return;
            if (_instance == null) Create();
            _instance.StartCoroutine(_instance.Run(sceneName, duration, color, beforeLoad));
        }

        private static void Create()
        {
            var go = new GameObject("ScreenFader");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // di atas semua UI scene

            var imageGo = new GameObject("Fade");
            imageGo.transform.SetParent(go.transform, false);
            var image = imageGo.AddComponent<Image>();
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            imageGo.SetActive(false);

            _instance = go.AddComponent<ScreenFader>();
            _instance._image = image;
        }

        private IEnumerator Run(string sceneName, float duration, Color color, Action beforeLoad)
        {
            IsBusy = true;
            _image.gameObject.SetActive(true);
            yield return Fade(color, 0f, 1f, duration);

            beforeLoad?.Invoke();
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (op != null && !op.isDone) yield return null;
            yield return null; // beri kesempatan Start() di scene baru berjalan

            yield return Fade(color, 1f, 0f, duration);
            _image.gameObject.SetActive(false);
            IsBusy = false;
        }

        private IEnumerator Fade(Color color, float from, float to, float duration)
        {
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                color.a = Mathf.Lerp(from, to, t / duration);
                _image.color = color;
                yield return null;
            }
            color.a = to;
            _image.color = color;
        }
    }
}
