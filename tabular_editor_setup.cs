// ============================================================================
// TABULAR EDITOR 2 SCRIPT - AUTOMATED MODEL & DAX SETUP
// ============================================================================
// Instructions:
// 1. Install Tabular Editor 2 (free): https://github.com/TabularEditor/TabularEditor/releases
// 2. In Power BI Desktop (with your 6 Power Query tables loaded), go to:
//    External Tools -> Tabular Editor
// 3. In Tabular Editor: File -> Open -> Script (or paste into C# Script tab)
// 4. Press F5 (Run).
// 5. Press Ctrl+S (Save) to push all changes directly into Power BI Desktop!
// ============================================================================

// 1. Create DimDate calculated table
if (!Model.Tables.Contains("DimDate")) {
    var dimDate = Model.AddCalculatedTable("DimDate", @"
VAR MinDate = DATE(2014, 1, 1)
VAR MaxDate = DATE(2018, 12, 31)
RETURN
ADDCOLUMNS(
    CALENDAR(MinDate, MaxDate),
    ""Year"", YEAR([Date]),
    ""Quarter"", ""Q"" & FORMAT([Date], ""Q""),
    ""YearQuarter"", YEAR([Date]) & ""-Q"" & FORMAT([Date], ""Q""),
    ""MonthNumber"", MONTH([Date]),
    ""MonthName"", FORMAT([Date], ""MMMM""),
    ""MonthShort"", FORMAT([Date], ""MMM""),
    ""YearMonth"", FORMAT([Date], ""yyyy-MM""),
    ""YearMonthSort"", YEAR([Date]) * 100 + MONTH([Date]),
    ""DayOfWeek"", WEEKDAY([Date], 2)
)");
    dimDate.DataCategory = "Time";
}

// Note: After Ctrl+S in Power BI Desktop, right-click DimDate -> Mark as date table -> [Date],
// and set Sort by Column on YearMonth -> YearMonthSort, MonthName/MonthShort -> MonthNumber.

// 2. Add DiscountBand calculated column on FactSales
var fact = Model.Tables["FactSales"];
if (!fact.Columns.Contains("DiscountBand")) {
    fact.AddCalculatedColumn("DiscountBand", @"
SWITCH(
    TRUE(),
    FactSales[Discount] = 0, ""0% (No Discount)"",
    FactSales[Discount] <= 0.20, ""1% - 20%"",
    FactSales[Discount] <= 0.40, ""21% - 40%"",
    ""> 40%""
)");
}

// 3. Set Geography Data Categories
var dimGeo = Model.Tables["DimGeography"];
if (dimGeo.Columns.Contains("State")) dimGeo.Columns["State"].DataCategory = "StateOrProvince";
if (dimGeo.Columns.Contains("Country")) dimGeo.Columns["Country"].DataCategory = "Country";
if (dimGeo.Columns.Contains("City")) dimGeo.Columns["City"].DataCategory = "City";
if (dimGeo.Columns.Contains("PostalCode")) dimGeo.Columns["PostalCode"].DataCategory = "PostalCode";

// 4. Helper to create 1:* single-direction relationships safely
Action<string, string, string, string, bool> addRel = (fromTable, fromCol, toTable, toCol, isActive) => {
    var tFrom = Model.Tables[fromTable];
    var tTo = Model.Tables[toTable];
    if (tFrom.Columns.Contains(fromCol) && tTo.Columns.Contains(toCol)) {
        bool exists = Model.Relationships.Any(r =>
            r.FromTable == tFrom && r.FromColumn.Name == fromCol &&
            r.ToTable == tTo && r.ToColumn.Name == toCol);
        if (!exists) {
            var rel = Model.AddRelationship();
            rel.FromColumn = tFrom.Columns[fromCol];
            rel.ToColumn = tTo.Columns[toCol];
            rel.FromCardinality = RelationshipEndCardinality.Many;
            rel.ToCardinality = RelationshipEndCardinality.One;
            rel.CrossFilteringBehavior = CrossFilteringBehavior.OneDirection;
            rel.IsActive = isActive;
        }
    }
};

// Wait for DimDate columns to materialize if newly created; if DimDate already has Date column:
if (Model.Tables["DimDate"].Columns.Contains("Date")) {
    addRel("FactSales", "OrderDate", "DimDate", "Date", true);
    addRel("FactSales", "ShipDate", "DimDate", "Date", false);
}
addRel("FactSales", "CustomerID", "DimCustomer", "CustomerID", true);
addRel("FactSales", "ProductID", "DimProduct", "ProductID", true);
addRel("FactSales", "GeographyKey", "DimGeography", "GeographyKey", true);
addRel("FactSales", "ShipModeKey", "DimShipMode", "ShipModeKey", true);

// 5. Hide technical keys
string[] factHide = { "RowID", "OrderDate", "ShipDate", "CustomerID", "ProductID", "GeographyKey", "ShipModeKey" };
foreach (var c in factHide) {
    if (fact.Columns.Contains(c)) fact.Columns[c].IsHidden = true;
}
if (dimGeo.Columns.Contains("GeographyKey")) dimGeo.Columns["GeographyKey"].IsHidden = true;
if (Model.Tables["DimShipMode"].Columns.Contains("ShipModeKey"))
    Model.Tables["DimShipMode"].Columns["ShipModeKey"].IsHidden = true;

// 6. Create _Measures table & add all 18 DAX measures
Table mTable;
if (!Model.Tables.Contains("_Measures")) {
    mTable = Model.AddCalculatedTable("_Measures", @"DATATABLE(""Placeholder"", STRING, {{""""}})");
} else {
    mTable = Model.Tables["_Measures"];
}
if (mTable.Columns.Contains("Placeholder")) mTable.Columns["Placeholder"].IsHidden = true;

Action<string, string, string, string> addMeasure = (name, expr, fmt, folder) => {
    var m = mTable.Measures.Contains(name) ? mTable.Measures[name] : mTable.AddMeasure(name);
    m.Expression = expr;
    m.FormatString = fmt;
    m.DisplayFolder = folder;
};

// Financial KPIs
addMeasure("Total Sales", "SUM(FactSales[Sales])", "$#,0.00", "1. Financial KPIs");
addMeasure("Total Profit", "SUM(FactSales[Profit])", "$#,0.00", "1. Financial KPIs");
addMeasure("Profit Margin %", "DIVIDE([Total Profit], [Total Sales], 0)", "0.00%", "1. Financial KPIs");
addMeasure("Total Quantity", "SUM(FactSales[Quantity])", "#,0", "1. Financial KPIs");
addMeasure("Average Discount", "AVERAGE(FactSales[Discount])", "0.00%", "1. Financial KPIs");
addMeasure("Average Order Value", "DIVIDE([Total Sales], [Total Orders], 0)", "$#,0.00", "1. Financial KPIs");
addMeasure("Monthly Average Sales", "AVERAGEX(VALUES(DimDate[YearMonth]), [Total Sales])", "$#,0.00", "1. Financial KPIs");

// Order & Customer KPIs
addMeasure("Total Orders", "DISTINCTCOUNT(FactSales[OrderID])", "#,0", "2. Order & Customer KPIs");
addMeasure("Total Customers", "DISTINCTCOUNT(FactSales[CustomerID])", "#,0", "2. Order & Customer KPIs");
addMeasure("Sales per Customer", "DIVIDE([Total Sales], [Total Customers], 0)", "$#,0.00", "2. Order & Customer KPIs");

// Time Intelligence
addMeasure("Sales Previous Year", "CALCULATE([Total Sales], SAMEPERIODLASTYEAR(DimDate[Date]))", "$#,0.00", "3. Time Intelligence");
addMeasure("Sales YoY Growth %", "VAR PrevSales = [Sales Previous Year]\nRETURN\nDIVIDE([Total Sales] - PrevSales, PrevSales, BLANK())", "0.00%", "3. Time Intelligence");
addMeasure("Profit Previous Year", "CALCULATE([Total Profit], SAMEPERIODLASTYEAR(DimDate[Date]))", "$#,0.00", "3. Time Intelligence");
addMeasure("Profit YoY Growth %", "VAR PrevProfit = [Profit Previous Year]\nRETURN\nDIVIDE([Total Profit] - PrevProfit, ABS(PrevProfit), BLANK())", "0.00%", "3. Time Intelligence");

// Top-N & Shipping
addMeasure("Top Product by Sales", "MAXX(TOPN(1, VALUES(DimProduct[ProductName]), [Total Sales], DESC), DimProduct[ProductName])", "", "4. Top-N & Shipping");
addMeasure("Top Category by Sales", "MAXX(TOPN(1, VALUES(DimProduct[Category]), [Total Sales], DESC), DimProduct[Category])", "", "4. Top-N & Shipping");
addMeasure("Top Region by Sales", "MAXX(TOPN(1, VALUES(DimGeography[Region]), [Total Sales], DESC), DimGeography[Region])", "", "4. Top-N & Shipping");
addMeasure("Total Sales by Ship Date", "CALCULATE([Total Sales], USERELATIONSHIP(FactSales[ShipDate], DimDate[Date]))", "$#,0.00", "4. Top-N & Shipping");
addMeasure("Avg Ship Delay (Days)", "AVERAGE(FactSales[ShipDelayDays])", "0.0", "4. Top-N & Shipping");
