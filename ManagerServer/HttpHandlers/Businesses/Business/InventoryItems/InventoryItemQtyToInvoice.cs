using System.Collections.Generic;
using System.Linq;
using ManagerServer.Globalization;
using ManagerServer.Attributes;
using ManagerServer.Model;

namespace ManagerServer.HttpHandlers.Businesses.Business.InventoryItems
{
    [ProtoContract]
    [Title(nameof(Strings.InventoryItems), nameof(Strings.QtyToInvoice))]
    [Guide("The **Qty to Invoice** screen displays deliveries that have not been invoiced yet, organized by customer.")]
    [Guide("This screen tracks inventory items that have been delivered to customers but not yet invoiced.")]
    [Guide("The quantities shown are no longer on hand, but they remain part of the quantity you own until a sales invoice is issued.")]
    [Columns]
    internal sealed class InventoryItemQtyToInvoice : NakedObjectsWithCustomFields<Tuple<ManagerServer.Model.Customer, decimal>>
    {
        [ProtoMember(1)] public Guid InventoryItem;

        protected override void InnerGet4(Context context)
        {
            var database = ApplicationData.Businesses.Get(Business);

            var inventoryTransactions = new List<Transaction>();
            inventoryTransactions.AddRange(database.OfType<DeliveryNote>());
            inventoryTransactions.AddRange(database.OfType<SalesInvoice>());
            inventoryTransactions.AddRange(database.OfType<CreditNote>());
            inventoryTransactions.AddRange(database.OfType<InventoryItemStartingBalance>());

            var list = inventoryTransactions
                .SelectMany(x => x.GetGeneralLedgerTransactions(database))
                .Where(x => x.GeneralLedgerAccount.IsInventoryOnHand)
                .Where(x => x.InventoryItem?.Key == InventoryItem)
                .Where(x => x.Customer != null)
                .Where(x => x.QtyToDeliver != 0m)
                .Select(x => new Tuple<Customer, decimal>(x.Customer, x.QtyToDeliver))
                .ToArray();

            // A negative Qty to Deliver balance is a quantity delivered but not yet invoiced. It is shown here as a positive figure.
            context.Set<Array>(list.GroupBy(x => x.Item1).Select(x => new Tuple<Customer, decimal>(x.Key, x.Sum(y => y.Item2))).Where(x => x.Item2 < 0m).Select(x => new Tuple<Customer, decimal>(x.Item1, x.Item2 * -1m)).OrderByDescending(x => x.Item2).ToArray());

            base.InnerGet4(context);
        }

        [Default]
        [Guid("4a1d0603-602b-4f92-9fc3-fe025ca795f4")]
        [Guide("Shows the customer who has received items that are not yet invoiced.")]
        public NamedObject[] GetCustomer(Tuple<ManagerServer.Model.Customer, decimal>[] rows)
        {
            return rows.Select(x => x.Item1).ToArray();
        }

        [Default, Right, Sum, Bold]
        [Guid("d0f631ae-1c76-49d1-9bb4-9b748ebb5b55")]
        [Guide("Shows the quantity of items delivered to each customer but not yet invoiced.")]
        [Guide("Click the **quantity** to view the detailed transactions that make up this quantity.")]
        public Tuple<decimal, BusinessTemplate>[] GetQtyToInvoice(Tuple<ManagerServer.Model.Customer, decimal>[] rows)
        {
            var referrer = this.ToUrl();
            return rows.Select(x => new Tuple<decimal, BusinessTemplate>(x.Item2, new InventoryItemQtyToDeliverTransactions() { Business = Business, InventoryItem = InventoryItem, Customer = x.Item1.Key, Referrer = referrer })).ToArray();
        }
    }
}