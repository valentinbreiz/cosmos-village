using System;

namespace Village;

/// <summary>What is shown of a skill. `Part`: how far to the next level, from 0 to 1.</summary>
public sealed class BodySkill
{
    public readonly string Key, Name, Thing, Says;
    public readonly double Level, Part;

    public BodySkill(string key, string name, string thing, double level, double part, string says)
    {
        Key = key; Name = name; Thing = thing; Level = level; Part = part; Says = says;
    }
}

/// <summary>All the skills of a member, and the level of them all together.</summary>
public sealed class BodySkills
{
    public readonly Rows<BodySkill> Skills;
    public readonly double Level;
    public BodySkills(Rows<BodySkill> skills, double level) { Skills = skills; Level = level; }
}

/// <summary>
/// How the player is (body.js): their hearts, what is left of their last meals,
/// and what they are good at. The rules are body.py's; the live server counts
/// all of it, and a level is worked out here from how often a thing was done.
/// </summary>
public static class Body
{
    private const int Many = 5;

    /// <summary>`Mends`: from how much food on the hearts come back.</summary>
    private static BodyBook s_rules = NoRules();

    private static BodyBook NoRules() => new BodyBook { Full = 100, Hearts = 10, Mends = 50, Steps = Rows.Of(0.0), Skills = new Rows<Skill>() };

    /// <summary>To be called with `body` of the scene, before the engine starts.</summary>
    public static void Know(BodyBook? said)
    {
        if (said != null)
        {
            s_rules = said;
        }
    }

    public static BodyBook Rules => s_rules;

    /// <summary>The level of whoever did it that many times.</summary>
    public static double LevelOf(double many) => s_rules.Steps.Where(step => many >= step).Count;

    /// <summary>What a skill is called, or null for none there is.</summary>
    public static string? SkillName(string key)
    {
        Skill? skill = s_rules.Skills.Find(one => one.Key == key);
        return skill == null ? null : skill.Name;
    }

    /// <summary>The pictures of a row that are full, by halves: some food left is never shown as none.</summary>
    public static double RowOf(double value, double full) => Math.Ceiling(2.0 * Many * value / full) / 2;

    /// <summary>
    /// What is shown of the skills of whoever did each so often, a plain
    /// { skill: how often }, and the level of them all together: one more for
    /// each level of any.
    /// </summary>
    public static BodySkills SkillsOf(object? done)
    {
        Rows<double> steps = s_rules.Steps;
        Rows<Skill> all = s_rules.Skills;
        Rows<BodySkill> skills = new Rows<BodySkill>();
        double sum = 1;
        for (int i = 0; i < all.Count; i++)
        {
            Skill one = all[i];
            double many = done == null ? 0 : Js.Field<double?>(done, one.Key) ?? 0;
            int level = steps.Where(step => many >= step).Count;
            double part = level >= steps.Count ? 1 : (many - steps[level - 1]) / (steps[level] - steps[level - 1]);
            string says = Js.Put(one.Says, "{}", Js.Text(Js.Round(one.Least + (one.More * (level - 1)))));
            skills.Add(new BodySkill(one.Key, one.Name, one.Thing, level, part, says));
            sum += level - 1;
        }

        return new BodySkills(skills, sum);
    }

    /// <summary>How many hearts and how much food, in words.</summary>
    public static string CountOf(double food, double hearts)
    {
        return "Hearts: " + Js.Text(hearts / 2) + " of " + Js.Text(s_rules.Hearts / 2) + ". Food: " + Js.Text(food) + " of " + Js.Text(s_rules.Full);
    }

    /// <summary>What the panel says of it, in a line.</summary>
    public static string WordsOf(double food, double hearts)
    {
        if (hearts == 0)
        {
            return "You are a ghost: eat something to come back.";
        }

        if (food == 0)
        {
            return "Your stomach is empty: eat, or you lose hearts as you go.";
        }

        if (hearts >= s_rules.Hearts)
        {
            return "Walking, digging and fishing make you hungry.";
        }

        return food >= s_rules.Mends ? "Your hearts are coming back." : "Your hearts come back once you are half full.";
    }
}
