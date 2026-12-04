using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using QuoteCompare.Core;

namespace QuoteCompare.Web.Models;

public sealed class ComparisonForm
{
    [Required(ErrorMessage = "عنوان مقایسه را وارد کنید.")]
    [StringLength(100, ErrorMessage = "عنوان مقایسه حداکثر ۱۰۰ نویسه است.")]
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
    public const int RialDigits = 18;
    public const int DepositRialDigits = 19;
    private const string MaximumRialAmount = "999999999999999999";
    [Required(ErrorMessage = "نام تامین‌کننده را وارد کنید.")]
    [StringLength(80, ErrorMessage = "نام تامین‌کننده حداکثر ۸۰ نویسه است.")]
    public string Supplier { get; set; } = "";

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "مبلغ پیشنهاد را وارد کنید.")]
    [NonZeroQuotePrice(ErrorMessage = "مبلغ پیشنهادی نمی‌تواند صفر باشد.")]
    [Range(typeof(long), "0", MaximumRialAmount, ErrorMessage = "مبلغ پیشنهادی حداکثر ۱۸ رقم است.")]
    public long? Price { get; set; } = 0;

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "هزینه حمل را وارد کنید.")]
    [Range(typeof(long), "0", MaximumRialAmount, ErrorMessage = "هزینه حمل حداکثر ۱۸ رقم است.")]
    public long? Shipping { get; set; } = 0;

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Range(0, 3650, ErrorMessage = "زمان تحویل باید بین صفر تا ۳٬۶۵۰ روز باشد.")]
    public int? DeliveryDays { get; set; }

    public string DepositMode { get; set; } = "percent";

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "مقدار پیش‌پرداخت را وارد کنید.")]
    public decimal? DepositValue { get; set; } = 0;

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

    public Quote ToQuote() => new(Supplier.Trim(), Price!.Value, Shipping!.Value, DeliveryDays,
        DepositMode == "percent" ? DepositValue!.Value : 0,
        DepositMode == "amount" ? DepositValue!.Value : null);
}

internal sealed class NonZeroQuotePriceAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is not long amount || amount != 0;
}
