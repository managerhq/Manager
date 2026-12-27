using System.Linq;
using ManagerServer.Globalization;
using ManagerServer.Model;
using ManagerServer.Attributes;

namespace ManagerServer.HttpHandlers.Businesses.Business.Suppliers
{
    [ProtoContract]
    [Title(nameof(Strings.Suppliers), nameof(Strings.QtyAwaitingInvoice))]
    [Guide("The *Suppliers - Qty Awaiting Invoice* screen displays inventory items that have been received from suppliers but not yet invoiced by them.")]
    [Guide("This screen helps you make sure that a purchase invoice is eventually entered for everything you have received.")]
    [Header("Accessing the Screen")]
    [Guide("To access the *Qty Awaiting Invoice* screen, go to the **Suppliers** tab.")]
    [TabScreenshot(icon: "fa-city", name: nameof(Strings.Suppliers))]
    [Guide("Then click the figure under the **Qty Awaiting Invoice** column for a specific supplier.")]
    [Guide("If you do not see the *Qty Awaiting Invoice* column, you will need to enable it using the **Edit Columns** function.")]
    [Header("How It Works")]
    [Guide("A goods receipt increases *Qty Awaiting Invoice*. A purchase invoice from the same supplier for the same inventory item decreases it.")]
    [Guide("The invoice does not have to be linked to the same purchase order as the goods receipt. Quantities are matched by supplier and inventory item.")]
    [Guide("When more has been invoiced than received, the difference is shown on the *Qty to Receive* screen instead.")]
    [Header("Working with Multiple Suppliers")]
    [Guide("By default, the screen shows *Qty Awaiting Invoice* figures for a specific supplier.")]
    [Guide("To view uninvoiced receipts for all suppliers, click the **X** button next to the supplier's name to remove the filter.")]
    [Header("Column Information")]
    [Guide("The screen contains the following columns:")]
    [Columns]
    internal sealed class SuppliersQtyAwaitingInvoice : NakedObjectsWithCustomFields<SuppliersQtyToReceive.Item>
    {
        [ProtoMember(1)] public Guid? Supplier;

        protected override void OnAfterHeader(Context context)
        {
            if (Supplier.HasValue)
            {
                using (Div(@class: "bg-yellow-50 p-4 border border-t-white"))
                {
                    using (Div(@class: "flex items-center"))
                    {
                        using (Span(@class: "border-amber-100 border-2 bg-amber-100 py-2 px-4 font-semibold text-amber-700")) Write(Strings.Supplier);
                        using (Span(@class: "border-amber-100 border-2 py-2 px-4 bg-white text-neutral-700")) Write(ApplicationData.Businesses.Get(Business)?.SingleOrDefault<ManagerServer.Model.Supplier>(Supplier.Value).GetCodeAndName());

                        var httpHandler = (SuppliersQtyAwaitingInvoice)this.MemberwiseClone();
                        httpHandler.Skip = 0;
                        httpHandler.Supplier = null;
                        using (A(href: httpHandler.ToUrl(), @class: "border-amber-100 border-2 bg-amber-100 py-2 px-4 text-amber-700 hover:text-amber-800")) I(@class: "fas fa-close");
                    }
                }
            }
            base.OnAfterHeader(context);
        }

        protected override void InnerGet4(Context context)
        {
            var database = ApplicationData.Businesses.Get(Business);

            // A negative Qty to Receive balance is a quantity received but not yet invoiced. It is shown here as a positive figure.
            var list = SuppliersQtyToReceive.GetBalances(database, Supplier)
                .Where(x => x.Qty < 0m)
                .Select(x => new SuppliersQtyToReceive.Item() { Supplier = x.Supplier, InventoryItem = x.InventoryItem, Qty = x.Qty * -1m })
                .OrderBy(x => x.Supplier.GetCodeAndName())
                .ThenByDescending(x => x.Qty)
                .ToArray();

            context.Set<Array>(list);

            base.InnerGet4(context);
        }

        [Default]
        [Guid("88e89eb1-7caa-4c5a-aca6-7f6f58b22514")]
        [Guide("The supplier who has delivered goods that are not yet invoiced.")]
        public NamedObject[] GetSupplier(SuppliersQtyToReceive.Item[] rows)
        {
            return rows.Select(x => x.Supplier).ToArray();
        }

        [Default]
        [Guid("2f1b458e-da38-4f40-95ab-c09acf7e5853")]
        [Guide("The *inventory item* that has been received but not yet invoiced.")]
        public NamedObject[] GetInventoryItem(SuppliersQtyToReceive.Item[] rows)
        {
            return rows.Select(x => x.InventoryItem).ToArray();
        }

        [Default, Right, Sum, Bold]
        [Guid("b1e6532a-8fa0-443c-9401-bcff1148226d")]
        [Guide("The quantity of each *inventory item* that has been received but not yet invoiced.")]
        [Guide("Click the quantity figure to view the goods receipts and purchase invoices for that specific supplier and inventory item combination.")]
        public Tuple<decimal, BusinessTemplate>[] GetQtyAwaitingInvoice(SuppliersQtyToReceive.Item[] rows)
        {
            var referrer = this.ToUrl();
            return rows.Select(x => new Tuple<decimal, BusinessTemplate>(x.Qty, new InventoryItems.InventoryItemQtyToReceiveTransactions() { Business = Business, Supplier = x.Supplier.Key, InventoryItem = x.InventoryItem.Key, Referrer = referrer })).ToArray();
        }
    }
}
