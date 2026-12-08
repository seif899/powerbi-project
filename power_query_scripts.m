// ============================================================================
// POWER QUERY (M) SCRIPTS - SAMPLE SUPERSTORE
// ============================================================================
// Instructions:
// 1. In Power BI Desktop: Get Data -> Text/CSV -> Select "Sample - Superstore.csv"
//    (Encoding: 1252 / Western European or UTF-8, Delimiter: Comma).
// 2. Name the staging query "Stg_Superstore" and UNCHECK "Enable load".
// 3. Create Blank Queries for each table below and paste the M code in
//    Advanced Editor.
// ============================================================================

// ----------------------------------------------------------------------------
// 1. Stg_Superstore (Staging Query - Disable Load)
// ----------------------------------------------------------------------------
let
    Source = Csv.Document(
        File.Contents("C:\projet-powerbi\Sample - Superstore.csv"),
        [Delimiter=",", Columns=21, Encoding=1252, QuoteStyle=QuoteStyle.Csv]
    ),
    PromotedHeaders = Table.PromoteHeaders(Source, [PromoteAllScalars=true]),
    RemovedExactDuplicates = Table.Distinct(PromotedHeaders),
    TypedColumns = Table.TransformColumnTypes(
        RemovedExactDuplicates,
        {
            {"Row ID", Int64.Type},
            {"Order ID", type text},
            {"Ship Mode", type text},
            {"Customer ID", type text},
            {"Customer Name", type text},
            {"Segment", type text},
            {"Country", type text},
            {"City", type text},
            {"State", type text},
            {"Postal Code", type text},
            {"Region", type text},
            {"Product ID", type text},
            {"Category", type text},
            {"Sub-Category", type text},
            {"Product Name", type text},
            {"Sales", type number},
            {"Quantity", Int64.Type},
            {"Discount", type number},
            {"Profit", type number}
        },
        "en-US"
    ),
    ParsedDates = Table.TransformColumnTypes(
        TypedColumns,
        {
            {"Order Date", type date},
            {"Ship Date", type date}
        },
        "en-US"
    ),
    CleanPostalCode = Table.TransformColumns(
        ParsedDates,
        {
            {"Postal Code", each if _ = null or Text.Trim(_) = "" then "00000" else Text.PadStart(Text.Trim(_), 5, "0"), type text}
        }
    ),
    TrimmedText = Table.TransformColumns(
        CleanPostalCode,
        {
            {"Order ID", Text.Trim, type text},
            {"Customer ID", Text.Trim, type text},
            {"Customer Name", Text.Trim, type text},
            {"Product ID", Text.Trim, type text},
            {"Product Name", Text.Trim, type text}
        }
    )
in
    TrimmedText

// ----------------------------------------------------------------------------
// 2. DimCustomer
// ----------------------------------------------------------------------------
let
    Source = Stg_Superstore,
    SelectedCols = Table.SelectColumns(Source, {"Customer ID", "Customer Name", "Segment"}),
    DistinctCustomers = Table.Distinct(SelectedCols, {"Customer ID"}),
    RenamedCols = Table.RenameColumns(DistinctCustomers, {
        {"Customer ID", "CustomerID"},
        {"Customer Name", "CustomerName"}
    })
in
    RenamedCols

// ----------------------------------------------------------------------------
// 3. DimProduct
// ----------------------------------------------------------------------------
let
    Source = Stg_Superstore,
    SelectedCols = Table.SelectColumns(Source, {"Product ID", "Product Name", "Category", "Sub-Category"}),
    DistinctProducts = Table.Distinct(SelectedCols, {"Product ID"}),
    RenamedCols = Table.RenameColumns(DistinctProducts, {
        {"Product ID", "ProductID"},
        {"Product Name", "ProductName"},
        {"Sub-Category", "SubCategory"}
    })
in
    RenamedCols

// ----------------------------------------------------------------------------
// 4. DimGeography
// ----------------------------------------------------------------------------
let
    Source = Stg_Superstore,
    SelectedCols = Table.SelectColumns(Source, {"Country", "Region", "State", "City", "Postal Code"}),
    DistinctGeo = Table.Distinct(SelectedCols, {"Country", "Region", "State", "City", "Postal Code"}),
    AddedGeoKey = Table.AddIndexColumn(DistinctGeo, "GeographyKey", 1, 1, Int64.Type),
    RenamedCols = Table.RenameColumns(AddedGeoKey, {{"Postal Code", "PostalCode"}})
in
    RenamedCols

// ----------------------------------------------------------------------------
// 5. DimShipMode
// ----------------------------------------------------------------------------
let
    Source = Stg_Superstore,
    SelectedCols = Table.SelectColumns(Source, {"Ship Mode"}),
    DistinctShipModes = Table.Distinct(SelectedCols, {"Ship Mode"}),
    AddedShipKey = Table.AddIndexColumn(DistinctShipModes, "ShipModeKey", 1, 1, Int64.Type),
    RenamedCols = Table.RenameColumns(AddedShipKey, {{"Ship Mode", "ShipMode"}})
in
    RenamedCols

// ----------------------------------------------------------------------------
// 6. FactSales
// ----------------------------------------------------------------------------
let
    Source = Stg_Superstore,
    MergedGeo = Table.NestedJoin(
        Source,
        {"Country", "Region", "State", "City", "Postal Code"},
        Table.Buffer(DimGeography),
        {"Country", "Region", "State", "City", "PostalCode"},
        "GeoTable",
        JoinKind.LeftOuter
    ),
    ExpandedGeo = Table.ExpandTableColumn(MergedGeo, "GeoTable", {"GeographyKey"}, {"GeographyKey"}),
    MergedShip = Table.NestedJoin(
        ExpandedGeo,
        {"Ship Mode"},
        Table.Buffer(DimShipMode),
        {"ShipMode"},
        "ShipTable",
        JoinKind.LeftOuter
    ),
    ExpandedShip = Table.ExpandTableColumn(MergedShip, "ShipTable", {"ShipModeKey"}, {"ShipModeKey"}),
    SelectedFactCols = Table.SelectColumns(
        ExpandedShip,
        {
            "Row ID", "Order ID", "Order Date", "Ship Date",
            "Customer ID", "Product ID", "GeographyKey", "ShipModeKey",
            "Sales", "Quantity", "Discount", "Profit"
        }
    ),
    RenamedCols = Table.RenameColumns(SelectedFactCols, {
        {"Row ID", "RowID"},
        {"Order ID", "OrderID"},
        {"Order Date", "OrderDate"},
        {"Ship Date", "ShipDate"},
        {"Customer ID", "CustomerID"},
        {"Product ID", "ProductID"}
    }),
    AddedShipDelay = Table.AddColumn(
        RenamedCols,
        "ShipDelayDays",
        each Duration.Days([ShipDate] - [OrderDate]),
        Int64.Type
    )
in
    AddedShipDelay
