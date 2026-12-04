namespace QuoteCompare.Web.Models;

public static class PersianNumber
{
    public static string Digits(string text) => new(text.Select(value => value switch
    {
        >= '0' and <= '9' => (char)('۰' + value - '0'),
        ',' => '٬',
        '.' => '٫',
        _ => value
    }).ToArray());
}
