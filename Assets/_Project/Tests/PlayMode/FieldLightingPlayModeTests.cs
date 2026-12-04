using System.Collections;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace PictoArcher.Tests.PlayMode
{
    /// <summary>本物の Light2D と FieldVisual.asset で、10 ウェーブごとに照明が変わるか。</summary>
    public class FieldLightingPlayModeTests
    {
        const string FieldVisualPath = "Assets/_Project/Data/Visuals/FieldVisual.asset";

        GameObject _lightObject;

        [TearDown] public void DestroyLight() => Object.Destroy(_lightObject);

        (FieldLightingSystem system, Light2D light, FieldVisual visual) NewSystem()
        {
            _lightObject = new GameObject("TestGlobalLight");
            var light = _lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Color.white;
            light.intensity = 1f;
            var visual = AssetDatabase.LoadAssetAtPath<FieldVisual>(FieldVisualPath);
            Assert.IsNotNull(visual);
            return (new FieldLightingSystem(light, visual), light, visual);
        }

        static void AssertColor(Color expected, Color actual, string message)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f, message);
            Assert.AreEqual(expected.g, actual.g, 1e-3f, message);
            Assert.AreEqual(expected.b, actual.b, 1e-3f, message);
        }

        [UnityTest]
        public IEnumerator Lighting_ChangesAtWaves11_21_31_And41()
        {
            var (system, light, visual) = NewSystem();
            foreach (int wave in new[] { 11, 21, 31, 41 })
            {
                system.ShowImmediately(wave - 1);
                var before = light.color;
                AssertColor(visual.LightingFor(wave - 1), before, "ウェーブ" + (wave - 1) + " の照明");

                system.ChangeTo(wave);
                system.Tick(visual.LightingFadeSeconds / 2f);
                var middle = light.color;
                system.Tick(visual.LightingFadeSeconds);
                AssertColor(visual.LightingFor(wave), light.color, "ウェーブ" + wave + " の照明に変わり終わる");
                Assert.AreNotEqual(before, light.color, "ウェーブ" + wave + " で照明が変わる");
                Assert.AreNotEqual(before, middle, "休みの間にゆっくり変わる");
                Assert.AreNotEqual(light.color, middle, "休みの間にゆっくり変わる");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Lighting_StaysWithinTheSameTenWaves()
        {
            var (system, light, visual) = NewSystem();
            system.ShowImmediately(11);
            var color = light.color;
            for (int wave = 12; wave <= 20; wave++)
            {
                system.ChangeTo(wave);
                system.Tick(visual.LightingFadeSeconds);
                AssertColor(color, light.color, "ウェーブ" + wave + " でも同じ照明");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Intensity_FlickersOnlyOnWaves31To40()
        {
            var (system, light, visual) = NewSystem();
            system.ShowImmediately(35);
            float brightest = light.intensity;
            system.Tick(visual.LightingFlickerSeconds / 2f);
            Assert.Less(light.intensity, brightest, "31〜40 は明滅して暗くなる");
            Assert.Greater(light.intensity, 0.3f, "消えはしない");

            system.ShowImmediately(15);
            for (int i = 0; i < 8; i++)
            {
                system.Tick(visual.LightingFlickerSeconds / 8f);
                Assert.AreEqual(1f, light.intensity, 1e-4f, "11〜20 は明滅しない");
            }
            yield return null;
        }
    }
}
