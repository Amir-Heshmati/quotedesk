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

    public static ComparisonForm Sample() => new()
    {
        Title = "خرید تجهیزات ایمنی کارگاه",
        Quotes =
        [
            new() { Supplier = "صنایع آریا", Price = 96_000_000, Shipping = 8_000_000, DeliveryDays = 7, DepositPercent = 30 },
            new() { Supplier = "تامین سپهر", Price = 102_000_000, Shipping = 0, DeliveryDays = 3, DepositPercent = 50 },
            new() { Supplier = "تجهیزات البرز", Price = 95_000_000, Shipping = 12_000_000, DeliveryDays = 2, DepositPercent = 20 }
        ]
    };
}

public sealed class QuoteForm
{
    [Required(ErrorMessage = "نام تامین‌کننده را وارد کنید.")]
    [StringLength(80, ErrorMessage = "نام تامین‌کننده حداکثر ۸۰ نویسه است.")]
    public string Supplier { get; set; } = "";

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "مبلغ پیشنهاد را وارد کنید.")]
    [Range(typeof(long), "1", "1000000000000", ErrorMessage = "مبلغ پیشنهاد باید بین ۱ تا یک تریلیون تومان باشد.")]
    public long? Price { get; set; }

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "هزینه حمل را وارد کنید.")]
    [Range(typeof(long), "0", "1000000000000", ErrorMessage = "هزینه حمل باید بین صفر تا یک تریلیون تومان باشد.")]
    public long? Shipping { get; set; } = 0;

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "زمان تحویل را وارد کنید.")]
    [Range(0, 3650, ErrorMessage = "زمان تحویل باید بین صفر تا ۳٬۶۵۰ روز باشد.")]
    public int? DeliveryDays { get; set; }

    [ModelBinder(BinderType = typeof(PersianNumberBinder))]
    [Required(ErrorMessage = "درصد پیش‌پرداخت را وارد کنید.")]
    [Range(typeof(decimal), "0", "100", ErrorMessage = "درصد پیش‌پرداخت باید بین صفر تا ۱۰۰ باشد.")]
    public decimal? DepositPercent { get; set; }

    public Quote ToQuote() => new(Supplier.Trim(), Price!.Value, Shipping!.Value, DeliveryDays!.Value, DepositPercent!.Value);
}
