using static LanguageGenerator.Tests.Phrases;
namespace LanguageGenerator.Tests;

public class ValueListTests
{
    [Fact]
    public void Equals_SameItems_IsEqualWithTheSameHashCode()
    {
        ValueList<string> a = ["big", "old"];
        ValueList<string> b = ["big", "old"];

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equals_OtherItemsOrOrder_IsNotEqual()
    {
        ValueList<string> a = ["big", "old"];

        Assert.NotEqual(a, ["old", "big"]);
        Assert.NotEqual(a, ["big"]);
    }

    [Fact]
    public void Default_IsTheEmptyList()
    {
        Assert.Empty(default(ValueList<string>));
        Assert.Equal(default, (ValueList<string>)[]);
    }

    //the reason it exists: records holding one compare by their items
    [Fact]
    public void InARecord_GivesItValueEquality()
    {
        Assert.Equal(new NounPhrase(new Noun("dog", [new("big", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded()), new NounPhrase(new Noun("dog", [new("big", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded()));
        Assert.NotEqual(new NounPhrase(new Noun("dog", [new("big", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded()), new NounPhrase(new Noun("dog", [new("small", null)], null, new Determination.Bare(Number.Plural), null), null, new Unregarded()));
        Assert.Equal(BareNoun("dog", Number.Plural), new NounPhrase(new Noun("dog", [], null, new Determination.Bare(Number.Plural), null), null, new Unregarded()));
    }
}
