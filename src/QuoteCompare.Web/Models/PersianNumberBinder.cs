using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace QuoteCompare.Web.Models;

public sealed partial class PersianNumberBinder : IModelBinder
{
    [GeneratedRegex(@"^(?:[0-9]+|[0-9]{1,3}(?:,[0-9]{3})+)(?:\.[0-9]+)?$")]
    private static partial Regex NumberPattern();

    public Task BindModelAsync(ModelBindingContext context)
    {
        var value = context.ValueProvider.GetValue(context.ModelName);
        if (value == ValueProviderResult.None)
            return Task.CompletedTask;

        context.ModelState.SetModelValue(context.ModelName, value);
        if (string.IsNullOrWhiteSpace(value.FirstValue))
        {
            context.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        var text = new string(value.FirstValue.Trim().Select(Normalize).ToArray());
        var type = Nullable.GetUnderlyingType(context.ModelType);
        if (NumberPattern().IsMatch(text))
        {
            var digits = text.Replace(",", "");
            if (type == typeof(long) && long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
                context.Result = ModelBindingResult.Success(amount);
            else if (type == typeof(int) && int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var days))
                context.Result = ModelBindingResult.Success(days);
            else if (type == typeof(decimal) && decimal.TryParse(digits, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var percent))
                context.Result = ModelBindingResult.Success(percent);
        }

        if (!context.Result.IsModelSet)
            context.ModelState.TryAddModelError(context.ModelName, "عدد واردشده معتبر نیست.");

        return Task.CompletedTask;
    }

    private static char Normalize(char value) => value switch
    {
        >= '۰' and <= '۹' => (char)('0' + value - '۰'),
        >= '٠' and <= '٩' => (char)('0' + value - '٠'),
        '٬' => ',',
        '٫' => '.',
        _ => value
    };
}
