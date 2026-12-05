namespace NoMapOverhaul.Drawing;

/// <summary>
/// Whether a line's mesh still fits a drawing that has only moved. A panned drawing's points differ from the old ones by
/// float rounding, so points are compared within a tolerance. A join's shape comes from its segments' directions, and a
/// segment shorter than that tolerance can turn right round inside it, so each segment must also keep its own vector to
/// a hundredth of its length.
/// </summary>
public static class StrokeReuse
{
    public static bool SegmentHeld(float nowX, float nowY, float thenX, float thenY)
    {
        var dx = nowX - thenX;
        var dy = nowY - thenY;
        return dx * dx + dy * dy <= 1e-4f * (thenX * thenX + thenY * thenY);
    }
}
