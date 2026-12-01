using System;
using System.Collections.Generic;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>Models the live view can show alone on a studio floor. Add one line here for a new model.</summary>
    static class LiveViewModels
    {
        public sealed class Entry
        {
            public string Id, Name;
            public Action<Transform> Build;
        }

        public static readonly List<Entry> All = new List<Entry>();

        static void Add(string id, string name, Action<Transform> build) => All.Add(new Entry { Id = "model:" + id, Name = name, Build = build });

        static LiveViewModels()
        {
            Add("van", "Bus (rzęch)", p => VanModel.Create(p, 0));
            Add("yaris", "Yaris", p => YarisModel.Create(p, 0));
            for (int i = 0; i < 4; i++) { int k = i; Add("kart" + k, "Gokart, malowanie " + k, p => KartModel.Build(p, KartLivery.Of(k))); }
            for (int i = 0; i < 6; i++) { int k = i; Add("char" + k, "Postać, skin " + k, p => BlockyCharacterFactory.Create(p, k, "Gracz " + k)); }
            Add("lamp", "Latarka na ramię", p => LampModel.Build(p, true, 0));
            Add("extinguisher", "Gaśnica", p => ExtinguisherModel.Create(p, 0));
            Add("pamic", "Mikrofon (PA)", p => PaMicModel.Create(p, 0));
            Add("phone", "Telefon", p => PhoneModel.Create(p, 0));
            Add("handset", "Słuchawka (tarczowy)", p => RotaryHandsetModel.Create(p, 0));
            Add("rcremote", "Pilot RC", p => RcRemoteModel.Create(p, 0));
            Add("rod", "Rura / pręt", p => RodModel.Create(p, 0, true));
            Add("toygun", "Pistolet zabawka", p => ToyGunModel.Create(p, 0, true));
            for (int i = 0; i < 3; i++) { int k = i; Add("can" + k, "Puszka, marka " + k, p => SodaCan.Create(p, k, 0)); }
        }

        /// <summary>A neutral studio: floor, key, fill and rim light, soft ambient.</summary>
        public static void Studio()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.24f, 0.25f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.1f);
            Light(" Key", 1.0f, new Color(1f, 0.96f, 0.9f), Quaternion.Euler(40f, 145f, 0f), LightShadows.Soft);
            Light(" Fill", 0.35f, new Color(0.8f, 0.86f, 1f), Quaternion.Euler(25f, -40f, 0f), LightShadows.None);
            Light(" Rim", 0.5f, Color.white, Quaternion.Euler(15f, -160f, 0f), LightShadows.None);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = " Floor";
            floor.transform.localScale = Vector3.one * 4f;
            UnityEngine.Object.DestroyImmediate(floor.GetComponent<Collider>());
            var fm = new Material(Shader.Find("Standard")) { color = new Color(0.26f, 0.26f, 0.27f) };
            fm.SetFloat("_Glossiness", 0.12f);
            floor.GetComponent<Renderer>().sharedMaterial = fm;
        }

        static void Light(string name, float intensity, Color c, Quaternion rot, LightShadows sh)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = intensity;
            l.color = c;
            l.shadows = sh;
            l.transform.rotation = rot;
        }
    }
}
