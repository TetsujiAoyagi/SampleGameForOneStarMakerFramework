#nullable enable

using System;
using NUnit.Framework;
using UnityEngine;

namespace OneStarMaker.UnityFreeTests.StandIns
{
    /// <summary>
    /// The JsonUtility behaviour that code tested outside Unity relies on.
    /// This file uses nothing but NUnit and UnityEngine.JsonUtility, so it compiles inside Unity as well:
    /// run there, it checks the engine; run here, it checks the stand-in. Both must agree.
    /// </summary>
    public sealed class JsonUtilityConformanceTests
    {
        [Serializable]
        public sealed class Inner
        {
            public string text = "";
            public int number = 3;
        }

        [Serializable]
        public sealed class Sample
        {
            public int version = 1;
            public string name = "";
            public long size;
            public bool flag;
            public Inner inner = new Inner();
            public string[] tags = Array.Empty<string>();
            public Inner[] items = Array.Empty<Inner>();
            [SerializeField] private int serializedPrivate = 7;
            private int plainPrivate = 9;
            [NonSerialized] public int nonSerialized = 11;
            public int Property { get; set; } = 13;

            public int SerializedPrivate => serializedPrivate;
            public int PlainPrivate => plainPrivate;
        }

        [Serializable]
        public sealed class Nulls
        {
            public string? text;
            public string[]? tags;
            public Inner? inner;
        }

        [Test]
        public void ToJson_WritesSerializedFieldsInDeclarationOrder()
            => Assert.That(JsonUtility.ToJson(new Sample()), Is.EqualTo(
                "{\"version\":1,\"name\":\"\",\"size\":0,\"flag\":false,\"inner\":{\"text\":\"\",\"number\":3},"
                + "\"tags\":[],\"items\":[],\"serializedPrivate\":7}"));

        [Test]
        public void ToJson_NullStringArrayAndObject_AreWrittenAsEmptyValues()
            => Assert.That(JsonUtility.ToJson(new Nulls()), Is.EqualTo("{\"text\":\"\",\"tags\":[],\"inner\":{\"text\":\"\",\"number\":3}}"));

        [Test]
        public void ToJson_PrettyPrint_UsesFourSpacesAndLineFeeds()
        {
            var json = JsonUtility.ToJson(new Sample { name = "a", tags = new[] { "x", "y" } }, true);
            Assert.That(json, Does.StartWith("{\n    \"version\": 1,\n    \"name\": \"a\",\n    \"size\": 0,"));
            Assert.That(json, Does.Contain("    \"tags\": [\n        \"x\",\n        \"y\"\n    ],\n    \"items\": [],"));
            Assert.That(json, Does.Contain("    \"inner\": {\n        \"text\": \"\",\n        \"number\": 3\n    },"));
            Assert.That(json, Does.EndWith("\n}"));
            Assert.That(json, Does.Not.Contain("\r"));
        }

        [Test]
        public void ToJson_EscapesQuotesBackslashesAndControlCharacters()
            => Assert.That(JsonUtility.ToJson(new Inner { text = "a\"b\\c\nd\te/あ" }),
                Is.EqualTo("{\"text\":\"a\\\"b\\\\c\\nd\\te/あ\",\"number\":3}"));

        [Test]
        public void FromJson_MissingFieldsKeepInitializerValues_AndUnknownKeysAreIgnored()
        {
            var sample = JsonUtility.FromJson<Sample>("{\"name\":\"x\",\"size\":5000000000,\"inner\":{\"text\":\"q\"},\"items\":[{\"number\":9}],\"unknown\":1}");
            Assert.That(sample.version, Is.EqualTo(1));
            Assert.That(sample.name, Is.EqualTo("x"));
            Assert.That(sample.size, Is.EqualTo(5000000000L));
            Assert.That(sample.inner.text, Is.EqualTo("q"));
            Assert.That(sample.inner.number, Is.EqualTo(3));
            Assert.That(sample.items.Length, Is.EqualTo(1));
            Assert.That(sample.items[0].number, Is.EqualTo(9));
            Assert.That(sample.SerializedPrivate, Is.EqualTo(7));
            Assert.That(sample.PlainPrivate, Is.EqualTo(9));
            Assert.That(sample.nonSerialized, Is.EqualTo(11));
            Assert.That(sample.Property, Is.EqualTo(13));
        }

        [Test]
        public void FromJson_ReadsOnlySerializedFields()
        {
            var sample = JsonUtility.FromJson<Sample>("{\"serializedPrivate\":70,\"plainPrivate\":90,\"nonSerialized\":110,\"Property\":130}");
            Assert.That(sample.SerializedPrivate, Is.EqualTo(70));
            Assert.That(sample.PlainPrivate, Is.EqualTo(9));
            Assert.That(sample.nonSerialized, Is.EqualTo(11));
            Assert.That(sample.Property, Is.EqualTo(13));
        }

        [Test]
        public void FromJson_RoundTripsWhatToJsonWrote()
        {
            var original = new Sample { version = 4, name = "n", size = 12, flag = true, tags = new[] { "t" }, items = new[] { new Inner { text = "i", number = 5 } } };
            var copy = JsonUtility.FromJson<Sample>(JsonUtility.ToJson(original, true));
            Assert.That(JsonUtility.ToJson(copy), Is.EqualTo(JsonUtility.ToJson(original)));
        }

        [Test]
        public void FromJson_EmptyText_ReturnsNull()
            => Assert.That(JsonUtility.FromJson<Sample>(""), Is.Null);

        [TestCase("{")]
        [TestCase("{\"name\":}")]
        [TestCase("not json")]
        public void FromJson_BrokenText_ThrowsArgumentException(string json)
            => Assert.Throws<ArgumentException>(() => JsonUtility.FromJson<Sample>(json));

        [Test]
        public void FromJsonOverwrite_KeepsFieldsTheTextDoesNotMention()
        {
            var sample = new Sample { name = "before", size = 8 };
            JsonUtility.FromJsonOverwrite("{\"name\":\"after\"}", sample);
            Assert.That(sample.name, Is.EqualTo("after"));
            Assert.That(sample.size, Is.EqualTo(8));
        }
    }
}
