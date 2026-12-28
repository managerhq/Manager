using System.Linq;
using ManagerServer.Globalization;
using ManagerServer.Model;
using ManagerServer.Attributes;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;

namespace ManagerServer.HttpHandlers.Businesses.Business.Customers
{
    [ProtoContract]
    [Title(nameof(Strings.Customers), nameof(Strings.QtyToInvoice))]
    [Guide("The *Customers - Qty to Invoice* screen displays inventory items that have been delivered to customers but not yet invoiced.")]
    [Guide("This screen helps you make sure that everything you have delivered is eventually invoiced.")]
    [Header("Accessing the Screen")]
    [Guide("To access the *Qty to Invoice* screen, go to the **Customers** tab.")]
    [TabScreenshot(icon: "fa-users-class", name: nameof(Strings.Customers))]
    [Guide("Then click the figure under the **Qty to Invoice** column for a specific customer.")]
    [Guide("If you do not see the *Qty to Invoice* column, you will need to enable it using the **Edit Columns** function.")]
    [Header("How It Works")]
    [Guide("A delivery note increases *Qty to Invoice*. A sales invoice for the same customer and inventory item decreases it.")]
    [Guide("The invoice does not have to be linked to the same sales order as the delivery note. Quantities are matched by customer and inventory item.")]
    [Guide("When more has been invoiced than delivered, the difference is shown on the *Qty to Deliver* screen instead.")]
    [Header("Creating Sales Invoices")]
    [Guide("When the screen shows a specific customer, you can invoice uninvoiced deliveries directly from this screen.")]
    [Guide("Select the inventory items you want to invoice and click the **New Sales Invoice** button.")]
    [Guide("A new sales invoice opens with the selected items and quantities already filled in. Unit prices and tax codes are taken from each inventory item.")]
    [Guide("Review the prices before clicking **Create**. Nothing is saved until you do.")]
    [Header("Working with Multiple Customers")]
    [Guide("By default, the screen shows *Qty to Invoice* figures for a specific customer.")]
    [Guide("To view uninvoiced deliveries for all customers, click the **X** button next to the customer's name to remove the filter.")]
    [Guide("The **New Sales Invoice** button is only available when the screen is filtered to a specific customer.")]
    [Header("Column Information")]
    [Guide("The screen contains the following columns:")]
    [Columns]
    internal sealed class CustomersQtyToInvoice : NakedObjectsWithCustomFields<CustomersQtyToDeliver.Item>
    {
        [ProtoMember(1)] public Guid? Customer;

        protected override void OnAfterHeader(Context context)
        {
            if (Customer.HasValue)
            {
                using (Div(@class: "bg-yellow-50 p-4 border border-t-white"))
                {
                    using (Div(@class: "flex items-center"))
                    {
                        using (Span(@class: "border-amber-100 border-2 bg-amber-100 py-2 px-4 font-semibold text-amber-700")) Write(Strings.Customer);
                        using (Span(@class: "border-amber-100 border-2 py-2 px-4 bg-white text-neutral-700")) Write(ApplicationData.Businesses.Get(Business)?.SingleOrDefault<ManagerServer.Model.Customer>(Customer.Value).GetCodeAndName());

                        var httpHandler = (CustomersQtyToInvoice)this.MemberwiseClone();
                        httpHandler.Skip = 0;
                        httpHandler.Customer = null;
                        using (A(href: httpHandler.ToUrl(), @class: "border-amber-100 border-2 bg-amber-100 py-2 px-4 text-amber-700 hover:text-amber-800")) I(@class: "fas fa-close");
                    }
                }
            }
            base.OnAfterHeader(context);
        }

        protected override void InnerGet4(Context context)
        {
            var database = ApplicationData.Businesses.Get(Business);

            // A negative Qty to Deliver balance is a quantity delivered but not yet invoiced. It is shown here as a positive figure.
            var list = CustomersQtyToDeliver.GetBalances(database, Customer)
                .Where(x => x.Qty < 0m)
                .Select(x => new CustomersQtyToDeliver.Item() { Customer = x.Customer, InventoryItem = x.InventoryItem, Qty = x.Qty * -1m })
                .OrderBy(x => x.Customer.GetCodeAndName())
                .ThenByDescending(x => x.Qty)
                .ToArray();

            context.Set<Array>(list);

            // Invoices need prices reviewed, so they are created one customer at a time through the form.
            if (Customer.HasValue && list.Any()) context.Set(new BatchOperation() { Name = Strings.NewSalesInvoice });

            base.InnerGet4(context);
        }

        public override Tuple<string, byte[]>[] GetBatchOperation(CustomersQtyToDeliver.Item[] rows)
        {
            return Serialize(nameof(CustomersQtyToInvoice), rows.Select(x => x.Qty != 0m ? new Tuple<Guid, Guid, Guid?, decimal>(x.InventoryItem.Key, x.Customer.Key, x.InventoryLocation?.Key, x.Qty) : null).ToArray());
        }

        protected override async Task InnerPost()
        {
            var rows = await Deserialize<Tuple<Guid, Guid, Guid?, decimal>>(nameof(CustomersQtyToInvoice));
            if (rows != null && rows.Select(x => x.Item2).Distinct().Count() == 1)
            {
                var database = ApplicationData.Businesses.Get(Business);

                // Start from form defaults so the new invoice behaves like one created from scratch.
                var salesInvoice = ProtoBuf.Serializer.DeepClone<SalesInvoice>(database.Single<SalesInvoice>());
                salesInvoice.IssueDate = DateTime.Today;
                salesInvoice.Lines = rows.Select(x =>
                {
                    var inventoryItem = database.SingleOrDefault<InventoryItem>(x.Item1);
                    return new SalesInvoice.Line()
                    {
                        Item = x.Item1,
                        Qty = x.Item4,
                        SalesUnitPrice = inventoryItem != null && inventoryItem.HasDefaultSalesUnitPrice ? inventoryItem.DefaultSalesUnitPrice : 0m,
                        TaxCode = inventoryItem != null && inventoryItem.HasDefaultTaxCode ? inventoryItem.DefaultTaxCode : null
                    };
                }).ToArray();

                using (var ms = new MemoryStream())
                {
                    ProtoBuf.Serializer.Serialize(ms, salesInvoice);

                    // The form sets the customer and billing address from the Customer parameter.
                    var referrer = this.ToUrl();
                    Response.Redirect(new SalesInvoices.SalesInvoiceForm() { Business = Business, Customer = rows[0].Item2, Data2 = ms.ToArray(), Referrer = referrer }.ToUrl());
                    return;
                }
            }

            await base.InnerPost();
        }

        [Default]
        [Guid("d96f5c85-82af-431e-8d53-3416bfdff215")]
        [Guide("The customer who has received goods that are not yet invoiced.")]
        public NamedObject[] GetCustomer(CustomersQtyToDeliver.Item[] rows)
        {
            return rows.Select(x => x.Customer).ToArray();
        }

        [Default]
        [Guid("f5647097-30cf-4aca-b03b-85d22b984cdd")]
        [Guide("The *inventory item* that has been delivered but not yet invoiced.")]
        public NamedObject[] GetInventoryItem(CustomersQtyToDeliver.Item[] rows)
        {
            return rows.Select(x => x.InventoryItem).ToArray();
        }

        [Default, Right, Sum, Bold]
        [Guid("e67930e1-b131-4dcd-ba6f-3ebbebd7598d")]
        [Guide("The quantity of each *inventory item* that has been delivered but not yet invoiced.")]
        [Guide("Click the quantity figure to view the delivery notes and sales invoices for that specific customer and inventory item combination.")]
        public Tuple<decimal, BusinessTemplate>[] GetQtyToInvoice(CustomersQtyToDeliver.Item[] rows)
        {
            var referrer = this.ToUrl();
            return rows.Select(x => new Tuple<decimal, BusinessTemplate>(x.Qty, new InventoryItems.InventoryItemQtyToDeliverTransactions() { Business = Business, Customer = x.Customer.Key, InventoryItem = x.InventoryItem.Key, Referrer = referrer })).ToArray();
        }
    }
}
