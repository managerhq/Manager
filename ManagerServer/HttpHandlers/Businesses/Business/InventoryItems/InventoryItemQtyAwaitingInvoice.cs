using System.Collections.Generic;
using System.Linq;
using ManagerServer.Globalization;
using ManagerServer.Attributes;
using ManagerServer.Model;

namespace ManagerServer.HttpHandlers.Businesses.Business.InventoryItems
{
    [ProtoContract]
    [Title(nameof(Strings.InventoryItems), nameof(Strings.QtyAwaitingInvoice))]
    [Guide("The **Qty Awaiting Invoice** screen displays receipts that suppliers have not invoiced yet, organized by supplier.")]
    [Guide("This screen tracks inventory items that have been received into stock but not yet invoiced by the supplier.")]
    [Guide("The quantities shown are already on hand, but they are not part of the quantity you own until a purchase invoice is entered.")]
    [Columns]
    internal sealed class InventoryItemQtyAwaitingInvoice : NakedObjectsWithCustomFields<Tuple<ManagerServer.Model.Supplier, decimal>>
    {
        [ProtoMember(1)] public Guid InventoryItem;

        protected override void InnerGet4(Context context)
        {
            var database = ApplicationData.Businesses.Get(Business);

            var inventoryTransactions = new List<Transaction>();
            inventoryTransactions.AddRange(database.OfType<GoodsReceipt>());
            inventoryTransactions.AddRange(database.OfType<PurchaseInvoice>());
            inventoryTransactions.AddRange(database.OfType<DebitNote>());
            inventoryTransactions.AddRange(database.OfType<InventoryItemStartingBalance>());

            var list = inventoryTransactions
                .SelectMany(x => x.GetGeneralLedgerTransactions(database))
                .Where(x => x.GeneralLedgerAccount.IsInventoryOnHand)
                .Where(x => x.InventoryItem?.Key == InventoryItem)
                .Where(x => x.Supplier != null)
                .Where(x => x.QtyToReceive != 0m)
                .Select(x => new Tuple<Supplier, decimal>(x.Supplier, x.QtyToReceive))
                .ToArray();

            // A negative Qty to Receive balance is a quantity received but not yet invoiced. It is shown here as a positive figure.
            context.Set<Array>(list.GroupBy(x => x.Item1).Select(x => new Tuple<Supplier, decimal>(x.Key, x.Sum(y => y.Item2))).Where(x => x.Item2 < 0m).Select(x => new Tuple<Supplier, decimal>(x.Item1, x.Item2 * -1m)).OrderByDescending(x => x.Item2).ToArray());

            base.InnerGet4(context);
        }

        [Default]
        [Guid("77f3137b-1cfb-4168-a998-663e70dbc95d")]
        [Guide("Displays the supplier who has delivered items that are not yet invoiced.")]
        public NamedObject[] GetSupplier(Tuple<ManagerServer.Model.Supplier, decimal>[] rows)
        {
            return rows.Select(x => x.Item1).ToArray();
        }

        [Default, Right, Sum, Bold]
        [Guid("cded5654-88c0-49ff-a77b-889beab4299e")]
        [Guide("Shows the quantity of items received from each supplier but not yet invoiced.")]
        [Guide("**Click on any quantity** to view the detailed list of transactions that make up this quantity.")]
        public Tuple<decimal, BusinessTemplate>[] GetQtyAwaitingInvoice(Tuple<ManagerServer.Model.Supplier, decimal>[] rows)
        {
            var referrer = this.ToUrl();
            return rows.Select(x => new Tuple<decimal, BusinessTemplate>(x.Item2, new InventoryItemQtyToReceiveTransactions() { Business = Business, InventoryItem = InventoryItem, Supplier = x.Item1.Key, Referrer = referrer })).ToArray();
        }
    }
}