using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterTCG.UnityUI
{
    // A curved dotted arrow from a source to the pointer (or a target).
    public sealed class TargetArrow : MonoBehaviour
    {
        private const int Dots = 18;
        private readonly List<Image> dots = new List<Image>();
        private Image head;
        private Image reticle;
        private float phase;

        public static TargetArrow Create(Transform parent)
        {
            RectTransform rt = UiKit.Stretch("TargetArrow", parent);
            var a = rt.gameObject.AddComponent<TargetArrow>();
            for (int i = 0; i < Dots; i++)
                a.dots.Add(UiKit.Img("Dot", rt, new Vector2(16, 16), Vector2.zero, SpriteFactory.Circle, Palette.Hostile));
            a.head = UiKit.Img("Head", rt, new Vector2(46, 46), Vector2.zero, SpriteFactory.Triangle, Palette.Hostile);
            a.reticle = UiKit.Img("Reticle", rt, new Vector2(110, 110), Vector2.zero, SpriteFactory.SoftGlow, Color.clear);
            a.Hide();
            return a;
        }

        public void Hide() => gameObject.SetActive(false);

        public void Show(Vector2 from, Vector2 to, bool onValidTarget)
        {
            gameObject.SetActive(true);
            phase += Time.deltaTime * 2.5f;
            Color c = onValidTarget ? Palette.Hostile : Palette.Hex("E8D9B8");
            Vector2 mid = (from + to) * 0.5f + new Vector2(0, Mathf.Min(220f, Vector2.Distance(from, to) * 0.3f));
            for (int i = 0; i < Dots; i++)
            {
                float t = ((i + phase % 1f) / Dots) * 0.94f;
                Vector2 p = Bezier(from, mid, to, t);
                Image d = dots[i];
                d.rectTransform.anchoredPosition = p;
                float s = Mathf.Lerp(10f, 20f, t);
                d.rectTransform.sizeDelta = new Vector2(s, s);
                d.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.35f, 1f, t));
            }
            Vector2 tip = Bezier(from, mid, to, 0.985f);
            Vector2 dir = (to - Bezier(from, mid, to, 0.9f)).normalized;
            head.rectTransform.anchoredPosition = tip;
            head.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            head.color = c;
            reticle.rectTransform.anchoredPosition = to;
            reticle.color = onValidTarget ? new Color(1f, 0.3f, 0.2f, 0.7f) : Color.clear;
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }
    }
}
