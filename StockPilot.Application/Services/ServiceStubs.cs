namespace StockPilot.Application.Services;

public interface IWarehouseService { }
public class WarehouseService : IWarehouseService { }

public interface IInventoryService { }
public class InventoryService : IInventoryService { }

public interface IStockTransferService { }
public class StockTransferService : IStockTransferService { }

public interface ISupplierService { }
public class SupplierService : ISupplierService { }

public interface IPurchaseOrderService { }
public class PurchaseOrderService : IPurchaseOrderService { }

public interface IGoodsReceiptService { }
public class GoodsReceiptService : IGoodsReceiptService { }

public interface ISalesService { }
public class SalesService : ISalesService { }

public interface IReportService { }
public class ReportService : IReportService { }

public interface IDashboardService { }
public class DashboardService : IDashboardService { }

public interface IUserService { }
public class UserService : IUserService { }
