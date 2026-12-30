using System;
using System.Globalization;
using System.Linq;
using ProjectMVC.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ProjectMVC.Services
{
    public class InvoicePdfService
    {
        static InvoicePdfService()
        {
            // QuestPDF Community License (Free for individuals and small businesses)
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public byte[] GenerateInvoicePdf(OrderViewModel order)
        {
            var document = new OrderInvoiceDocument(order);
            return document.GeneratePdf();
        }
    }

    public class OrderInvoiceDocument : IDocument
    {
        public OrderViewModel Order { get; }

        public OrderInvoiceDocument(OrderViewModel order)
        {
            Order = order;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Colors.Grey.Darken3).FontFamily("Segoe UI"));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().Element(ComposeFooter);
            });
        }

        private void ComposeHeader(IContainer container)
        {
            container.Column(col =>
            {
                col.Item().Row(row =>
                {
                    // Brand / Store Info
                    row.RelativeItem().Column(brand =>
                    {
                        brand.Item().Text("ShopSphere").FontSize(22).Bold().FontColor(Color.FromHex("#4f46e5"));
                        brand.Item().Text("Premium E-Commerce Marketplace").FontSize(9).FontColor(Colors.Grey.Medium);
                        brand.Item().PaddingTop(4).Text("ShopSphere Retail Pvt. Ltd.").FontSize(8.5f).SemiBold();
                        brand.Item().Text("GSTIN / Tax ID: 24AAACS1234F1Z8").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                        brand.Item().Text("support@shopsphere.com | +91 98765 43210").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                    });
                    
                    // Invoice Title & Meta
                    row.ConstantItem(220).Column(inv =>
                    {
                        inv.Item().AlignRight().Text("TAX INVOICE").FontSize(20).Bold().FontColor(Colors.Grey.Darken4);
                        inv.Item().AlignRight().Text($"Invoice #: INV-{Order.OrderId:D6}").FontSize(10).SemiBold().FontColor(Color.FromHex("#4f46e5"));
                        inv.Item().AlignRight().Text($"Order ID: #{Order.OrderId}").FontSize(9);
                        inv.Item().AlignRight().Text($"Order Date: {Order.OrderDate:dd MMM yyyy, hh:mm tt}").FontSize(8.5f);
                        inv.Item().AlignRight().Text($"Invoice Date: {DateTime.Now:dd MMM yyyy}").FontSize(8.5f);
                    });
                });

                col.Item().PaddingVertical(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.PaddingTop(4).Column(col =>
            {
                // Billing & Shipping Info Cards
                col.Item().Row(row =>
                {
                    // Sold To / Customer
                    row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                    {
                        c.Item().Text("BILL TO / CUSTOMER").FontSize(8.5f).Bold().FontColor(Color.FromHex("#4f46e5"));
                        c.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(Order.UserFullName) ? "Valued Customer" : Order.UserFullName).Bold();
                        c.Item().Text(string.IsNullOrWhiteSpace(Order.UserEmail) ? "N/A" : Order.UserEmail).FontColor(Colors.Grey.Darken2);
                        c.Item().PaddingTop(4).Text("Shipping Address:").FontSize(8).Bold().FontColor(Colors.Grey.Darken1);
                        c.Item().Text(string.IsNullOrWhiteSpace(Order.ShippingAddress) ? "Standard Shipping Address" : Order.ShippingAddress).FontSize(8.5f);
                    });

                    row.ConstantItem(15);

                    // Order & Payment Summary
                    row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(c =>
                    {
                        c.Item().Text("PAYMENT & ORDER STATUS").FontSize(8.5f).Bold().FontColor(Color.FromHex("#4f46e5"));
                        c.Item().PaddingTop(2).Row(r =>
                        {
                            r.RelativeItem().Text("Payment Method:").FontSize(8.5f);
                            r.RelativeItem().AlignRight().Text(Order.PaymentMethod ?? "COD").FontSize(8.5f).Bold();
                        });
                        c.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Payment Status:").FontSize(8.5f);
                            r.RelativeItem().AlignRight().Text(Order.PaymentStatus ?? "Unpaid").FontSize(8.5f).Bold()
                                .FontColor(Order.PaymentStatus == "Paid" ? Colors.Green.Darken2 : (Order.PaymentStatus == "Refunded" ? Colors.Orange.Darken2 : Colors.Red.Darken2));
                        });
                        c.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Fulfillment Status:").FontSize(8.5f);
                            r.RelativeItem().AlignRight().Text(Order.Status ?? "Pending").FontSize(8.5f).Bold()
                                .FontColor(Order.Status == "Delivered" ? Colors.Green.Darken2 : Color.FromHex("#4f46e5"));
                        });
                    });
                });

                col.Item().PaddingVertical(14);

                // Items Table
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(25);
                        columns.RelativeColumn(6);
                        columns.ConstantColumn(45);
                        columns.RelativeColumn(2.5f);
                        columns.RelativeColumn(2.5f);
                    });

                    // Table Header
                    table.Header(header =>
                    {
                        header.Cell().Background(Color.FromHex("#4f46e5")).Padding(6).Text("#").FontColor(Colors.White).Bold();
                        header.Cell().Background(Color.FromHex("#4f46e5")).Padding(6).Text("Item Description").FontColor(Colors.White).Bold();
                        header.Cell().Background(Color.FromHex("#4f46e5")).Padding(6).AlignCenter().Text("Qty").FontColor(Colors.White).Bold();
                        header.Cell().Background(Color.FromHex("#4f46e5")).Padding(6).AlignRight().Text("Unit Price").FontColor(Colors.White).Bold();
                        header.Cell().Background(Color.FromHex("#4f46e5")).Padding(6).AlignRight().Text("Total Amount").FontColor(Colors.White).Bold();
                    });

                    // Table Rows
                    int index = 1;
                    foreach (var item in Order.OrderItems)
                    {
                        var bg = index % 2 == 0 ? Colors.Grey.Lighten5 : Colors.White;

                        table.Cell().Background(bg).Padding(6).Text(index.ToString()).FontSize(8.5f);
                        table.Cell().Background(bg).Padding(6).Column(it =>
                        {
                            it.Item().Text(item.ProductName).FontSize(9).SemiBold();
                            it.Item().Text($"SKU: PROD-{item.ProductId:D4}").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        });
                        table.Cell().Background(bg).Padding(6).AlignCenter().Text(item.Quantity.ToString()).FontSize(8.5f);
                        table.Cell().Background(bg).Padding(6).AlignRight().Text($"INR {item.UnitPrice:N2}").FontSize(8.5f);
                        table.Cell().Background(bg).Padding(6).AlignRight().Text($"INR {item.Subtotal:N2}").FontSize(8.5f).Bold();

                        index++;
                    }
                });

                col.Item().PaddingTop(12);

                // Calculation Summary
                col.Item().Row(row =>
                {
                    row.RelativeItem(6).Column(terms =>
                    {
                        terms.Item().Text("Payment & Return Terms:").FontSize(8).Bold().FontColor(Colors.Grey.Darken2);
                        terms.Item().Text("• 7-day hassle-free replacement on damaged or defective items.").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        terms.Item().Text("• Computer generated tax invoice; no physical stamp/signature required.").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                        terms.Item().Text("• For warranty and inquiries, visit shopsphere.com/support").FontSize(7.5f).FontColor(Colors.Grey.Darken1);
                    });

                    var subtotal = Order.OrderItems.Sum(i => i.Subtotal);
                    var discount = subtotal > Order.TotalAmount ? subtotal - Order.TotalAmount : 0;

                    row.RelativeItem(4).Column(calc =>
                    {
                        calc.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Items Subtotal:").FontSize(8.5f);
                            r.RelativeItem().AlignRight().Text($"INR {subtotal:N2}").FontSize(8.5f);
                        });

                        if (discount > 0)
                        {
                            calc.Item().PaddingTop(2).Row(r =>
                            {
                                r.RelativeItem().Text("Discount Applied:").FontSize(8.5f).FontColor(Colors.Green.Darken2);
                                r.RelativeItem().AlignRight().Text($"- INR {discount:N2}").FontSize(8.5f).FontColor(Colors.Green.Darken2);
                            });
                        }

                        calc.Item().PaddingTop(2).Row(r =>
                        {
                            r.RelativeItem().Text("Shipping Fee:").FontSize(8.5f);
                            r.RelativeItem().AlignRight().Text("FREE").FontSize(8.5f).Bold().FontColor(Colors.Green.Darken2);
                        });

                        calc.Item().PaddingVertical(4).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                        calc.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Grand Total:").FontSize(11).Bold().FontColor(Color.FromHex("#4f46e5"));
                            r.RelativeItem().AlignRight().Text($"INR {Order.TotalAmount:N2}").FontSize(11).Bold().FontColor(Color.FromHex("#4f46e5"));
                        });

                        calc.Item().AlignRight().Text("(Inclusive of all applicable GST)").FontSize(7.5f).FontColor(Colors.Grey.Medium);
                    });
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.Column(col =>
            {
                col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                col.Item().PaddingTop(6).Row(row =>
                {
                    row.RelativeItem().Text("Thank you for shopping with ShopSphere!").FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                    row.RelativeItem().AlignRight().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            });
        }
    }
}
