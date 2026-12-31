namespace Amiki.Tests.Grades;

public class SemesterTests
{
    [Theory]
    [InlineData("2026-08-10", 2026, Term.First)]
    [InlineData("2026-12-31", 2026, Term.First)]
    [InlineData("2027-01-01", 2026, Term.Second)]
    [InlineData("2027-07-01", 2026, Term.Midyear)]
    public void A_date_falls_in_one(string day, int year, Term term) =>
        Assert.Equal(new Semester(year, term), Semester.On(DateTime.Parse(day)));

    [Fact]
    public void Midyears_arent_full_semesters()
    {
        var now = new Semester(2026, Term.First);
        var last = new Semester(2027, Term.Second);
        Assert.Equal(3, now.FullSemestersUntil(last));
        Assert.Equal(last, now.FullSemestersLater(3));
        Assert.Equal(0, last.FullSemestersUntil(now));
    }

    [Fact]
    public void It_survives_being_stored_and_sent()
    {
        var midyear = new Semester(2026, Term.Midyear);
        Assert.Equal(midyear, Semester.FromCode(midyear.Code));
        Assert.Equal(midyear, midyear.Next.Previous);
        Assert.Equal("Midyear 2027", midyear.Name);
        var json = AmikiJson.Create();
        Assert.Equal(midyear, System.Text.Json.JsonSerializer.Deserialize<Semester>(System.Text.Json.JsonSerializer.Serialize(midyear, json), json));
    }
}
