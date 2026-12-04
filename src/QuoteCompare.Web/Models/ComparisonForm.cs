using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using QuoteCompare.Core;

namespace QuoteCompare.Web.Models;

public sealed class ComparisonForm
{
    [Required(ErrorMessage = "نام خرید را وارد کنید.")]
    [StringLength(100, ErrorMessage = "نام خرید حداکثر ۱۰۰ نویسه است.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "پیشنهادها را وارد کنید.")]
    [MinLength(2, ErrorMessage = "حداقل دو پیشنهاد وارد کنید.")]
    [MaxLength(10, ErrorMessage = "حداکثر ده پیشنهاد وارد کنید.")]
    public List<QuoteForm> Quotes { get; set; } = [];

    public Quote[] ToQuotes() => Quotes.Select(quote => quote.ToQuote()).ToArray();

    public static ComparisonForm Blank() => new() { Quotes = [new(), new()] };

}

public sealed class QuoteForm : IValidatableObject
{
    [Required(ErrorMessage = "نام تامین‌کننده را وارد کنید.")]
    [StringLength(80, ErrorMessage = "نام تامین‌کننده حداکثر ۸۰ نویسه است.")]
    public string Supplier { get; set; } = "";

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "مبلغ پیشنهاد را وارد کنید.")]
    [Range(typeof(long), "1", "10000000000000", ErrorMessage = "مبلغ پیشنهاد باید بین ۱ تا ده تریلیون ریال باشد.")]
    public long? Price { get; set; }

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "هزینه حمل را وارد کنید.")]
    [Range(typeof(long), "0", "10000000000000", ErrorMessage = "هزینه حمل باید بین صفر تا ده تریلیون ریال باشد.")]
    public long? Shipping { get; set; } = 0;

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "زمان تحویل را وارد کنید.")]
    [Range(0, 3650, ErrorMessage = "زمان تحویل باید بین صفر تا ۳٬۶۵۰ روز باشد.")]
    public int? DeliveryDays { get; set; }

    public string DepositMode { get; set; } = "percent";

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "مقدار پیش‌پرداخت را وارد کنید.")]
    public decimal? DepositValue { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DepositMode is not ("percent" or "amount"))
        {
            yield return new ValidationResult("نوع پیش‌پرداخت را انتخاب کنید.", [nameof(DepositMode)]);
        }
        else if (DepositMode == "percent" && DepositValue is < 0 or > 100)
        {
            yield return new ValidationResult("درصد پیش‌پرداخت باید بین صفر تا ۱۰۰ باشد.", [nameof(DepositValue)]);
        }
        else if (DepositMode == "amount" && DepositValue is decimal amount &&
                 (amount < 0 || amount != decimal.Truncate(amount) || amount > Price + Shipping))
        {
            yield return new ValidationResult("پیش‌پرداخت ریالی باید عدد صحیحی بین صفر و هزینه نهایی باشد.", [nameof(DepositValue)]);
        }
    }

    public Quote ToQuote() => new(Supplier.Trim(), Price!.Value, Shipping!.Value, DeliveryDays!.Value,
        DepositMode == "percent" ? DepositValue!.Value : 0,
        DepositMode == "amount" ? DepositValue!.Value : null);
}
