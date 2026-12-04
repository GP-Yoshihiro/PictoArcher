using System;
using NUnit.Framework;
using PictoArcher.Game;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PictoArcher.Tests.EditMode
{
    public class TutorialSystemTests
    {
        [Test]
        public void MissingDefinition_Throws()
            => Assert.Throws<ArgumentNullException>(() => new TutorialSystem(null, null, null));

        [Test]
        public void DefinitionWithoutEnemies_Throws()
        {
            var definition = ScriptableObject.CreateInstance<TutorialDefinition>();
            try
            {
                Assert.Throws<ArgumentException>(() => new TutorialSystem(definition, null, null), "敵がつながっていないと、始まる前に気づける");
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }
    }
}
