# Rapport de Projet : Tableau de Bord Décisionnel avec Power BI
**Module :** Analyse et Fouille de Données  
**Jeu de données :** Sample - Superstore (2014–2017)

---

## 1. Objectif du projet
Ce projet consiste à concevoir et réaliser un tableau de bord interactif sous **Power BI** permettant d'analyser la performance commerciale, la rentabilité, le comportement des segments clients, la répartition géographique et l'impact des remises sur les profits d'une entreprise de distribution américaine (Superstore) sur la période **2014–2017**.

---

## 2. Jeu de données et audit initial
Le fichier source `Sample - Superstore.csv` contient **9 994 lignes** et **21 colonnes** (aucune valeur manquante, aucun doublon exact, `Row ID` unique pour chaque ligne).
- **Période des commandes (`Order Date`) :** du `03/01/2014` au `30/12/2017` (format US `MM/JJ/AAAA`).
- **Période d'expédition (`Ship Date`) :** du `07/01/2014` au `05/01/2018`.
- **Volumétrie :** 5 009 commandes distinctes (`Order ID`), 793 clients (`Customer ID`), 1 862 produits (`Product ID`), 3 catégories, 17 sous-catégories, 4 régions, 49 États, 531 villes.
- **Note sur les doublons :** 8 paires `(Order ID, Product ID)` apparaissent plusieurs fois (lignes de commande distinctes avec quantités ou remises différentes) ; elles sont conservées car elles représentent des transactions légitimes.

---

## 3. Préparation des données (Power Query)
Les transformations suivantes ont été implémentées (sans modifier le fichier CSV original) :
1. **Requête de staging (`Stg_Superstore`, chargement désactivé) :**
   - Importation CSV avec `QuoteStyle.Csv` (indispensable car certains noms de produits contiennent des virgules entre guillemets).
   - Étape explicite de dédoublonnage (`Table.Distinct`) et audit documenté (0 doublon exact, 0 valeur manquante, 8 paires `(Order ID, Product ID)` conservées).
   - Typage strict : `Row ID` et `Quantity` en entier (`Int64`), `Sales`, `Discount`, `Profit` en décimal, identifiants et libellés en texte.
   - Parsing des dates `Order Date` et `Ship Date` avec la locale **`en-US`** (`MM/dd/yyyy`).
   - Normalisation de `Postal Code` en texte sur 5 caractères (`Text.PadStart(..., 5, "0")`) avec gestion défensive des valeurs nulles (`"00000"`).
   - Nettoyage des espaces superflus (`Text.Trim`).
   - Création d'une colonne personnalisée `ShipDelayDays` dans `FactSales` (`Duration.Days([ShipDate] - [OrderDate])`) pour analyser les délais de livraison par mode d'expédition (`DimShipMode`).
2. **Séparation en tables du modèle en étoile :** création de `DimCustomer`, `DimProduct`, `DimGeography` (avec clé de substitution `GeographyKey`), `DimShipMode` (avec `ShipModeKey`) et `FactSales` (granularité : ligne de commande `RowID`).

---

## 4. Modèle de données (Schéma en étoile)
Le modèle suit une architecture **en étoile (Star Schema)** :
- **Table de faits (`FactSales`, 9 994 lignes) :** contient les clés étrangères (`OrderDate`, `ShipDate`, `CustomerID`, `ProductID`, `GeographyKey`, `ShipModeKey`) et les mesures numériques (`Sales`, `Quantity`, `Discount`, `Profit`).
- **Tables de dimensions :**
  - `DimDate` (table calculée DAX du `01/01/2014` au `31/12/2018`, marquée comme table de dates).
  - `DimCustomer` (clé `CustomerID`), `DimProduct` (clé `ProductID`), `DimGeography` (clé `GeographyKey`), `DimShipMode` (clé `ShipModeKey`).
- **Relations :** toutes en **1-à-plusieurs (`1:*`)** avec filtrage **unidirectionnel** de la dimension vers `FactSales`.
  - `DimDate[Date] -> FactSales[OrderDate]` : relation **active**.
  - `DimDate[Date] -> FactSales[ShipDate]` : relation **inactive** (activable via `USERELATIONSHIP`).
- **Colonnes techniques masquées :** `RowID`, `GeographyKey`, `ShipModeKey`, ainsi que les clés étrangères dans `FactSales`.

---

## 5. Mesures DAX principales
Toutes les mesures sont regroupées dans une table dédiée `_Measures` :
- **KPIs financiers :** `Total Sales` (`SUM(FactSales[Sales])`), `Total Profit` (`SUM(FactSales[Profit])`), `Profit Margin %` (`DIVIDE([Total Profit], [Total Sales], 0)`), `Average Discount` (`AVERAGE(FactSales[Discount])` — jamais sommée), `Average Order Value`, `Monthly Average Sales` (`AVERAGEX(VALUES(DimDate[YearMonth]), [Total Sales])`).
- **KPIs commandes & clients :** `Total Orders` (`DISTINCTCOUNT(FactSales[OrderID])`), `Total Customers` (`DISTINCTCOUNT(FactSales[CustomerID])`), `Sales per Customer`.
- **Intelligence temporelle :** `Sales Previous Year` (`CALCULATE([Total Sales], SAMEPERIODLASTYEAR(DimDate[Date]))`), `Sales YoY Growth %`, `Profit Previous Year`, `Profit YoY Growth %`.
- **Analyse Top-N & Expédition :** `Top Product by Sales`, `Top Category by Sales`, `Top Region by Sales` (via `TOPN` + `MAXX`), `Total Sales by Ship Date` (`USERELATIONSHIP`), `Avg Ship Delay (Days)` (`AVERAGE(FactSales[ShipDelayDays])`).

---

## 6. Conception du tableau de bord (3 pages)
1. **Page 1 — Executive Overview :** cartes KPI (Ventes, Profit, Marge %, Commandes, Moyenne mensuelle, Croissance YoY), jauge de marge (cible 15 %), courbe d'évolution Ventes & Profit par mois, ventes par région, matrice Catégorie × Année, segments `Year` et `Region`.

![Page 1 — Executive Overview](page1.PNG)

2. **Page 2 — Product & Profitability Analysis :** ventes et profit par catégorie/sous-catégorie (avec mise en forme conditionnelle sur le profit), Top 10 produits par ventes, Bottom 10 produits par profit, analyse **Remise vs Profit** (nuage de points + tranches `DiscountBand`), segments `Category` et `SubCategory`.

![Page 2 — Product & Profitability Analysis](page2.PNG)

3. **Page 3 — Customer & Geographic Analysis :** cartes KPI clients/livraison, ventes et marge par segment client, carte géographique des États-Unis par État, Top 10 clients par ventes, analyse des modes d'expédition et délai moyen (`DimShipMode`), segments `Region` et `Segment`.

![Page 3 — Customer & Geographic Analysis](page3.PNG)

---

## 7. Principaux enseignements métiers (Insights)
- **Performance globale :** Chiffre d'affaires total de **2 297 200,86 \$**, profit net de **286 397,02 \$** (marge globale de **12,47 %**) sur **5 009 commandes** et **793 clients**.
- **Croissance continue :** Les ventes progressent de **484 247 \$** (2014) à **733 215 \$** (2017), avec une amélioration de la marge de 10,23 % à 12,74 %.
- **Déséquilibre par catégorie :** **Technology** (836 154 \$, marge 17,40 %) et **Office Supplies** (719 047 \$, marge 17,04 %) génèrent 93,6 % du profit total. **Furniture** réalise 742 000 \$ de ventes mais seulement 18 451 \$ de profit (marge critique de **2,49 %**).
- **Impact destructeur des remises élevées :**
  - Sans remise (`0 %`) : **320 988 \$** de profit (marge **29,51 %**).
  - Remise modérée (`1–20 %`) : **100 785 \$** de profit (marge **11,91 %**).
  - Remise forte (`21–40 %`) : perte de **-35 817 \$** (marge **-15,30 %**).
  - Remise excessive (`> 40 %`) : perte de **-99 559 \$** (marge **-77,40 %**).
- **Performance régionale :** La région **West** domine en ventes (725 458 \$) et en marge (14,94 %), tandis que **Central** affiche la marge la plus faible (7,92 %).
