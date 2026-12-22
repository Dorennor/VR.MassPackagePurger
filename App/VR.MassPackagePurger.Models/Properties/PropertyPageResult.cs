namespace VR.MassPackagePurger.Models.Properties
{
    /// <summary>
    /// The lines of one Properties tab, or why there are none (<see cref="Detail"/>: the error text for Failed).
    /// </summary>
    public record PropertyPageResult(IReadOnlyList<PropertyRow> Rows, PropertyPageProblem Problem, string Detail = "")
    {
        public static PropertyPageResult Of(IReadOnlyList<PropertyRow> rows)
        {
            return new(rows, PropertyPageProblem.None);
        }

        public static PropertyPageResult Missing(PropertyPageProblem problem, string detail = "")
        {
            return new([], problem, detail);
        }
    }
}