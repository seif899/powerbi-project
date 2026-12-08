# Explication du Projet — Tableau de Bord Power BI
**Module :** Analyse et Fouille de Données  
**Jeu de données :** *Sample - Superstore* (2014–2017)

---

## 1. De quoi parle le projet ?
L'objectif de ce projet est d'analyser les ventes d'une entreprise de distribution américaine (*Superstore*) sur 4 ans (**2014 à 2017**) grâce à un tableau de bord interactif sous **Power BI**.  
L'idée n'est pas seulement d'afficher des chiffres, mais d'aider un manager à répondre à des questions simples et concrètes : *Qu'est-ce qui rapporte de l'argent ? Qu'est-ce qui en fait perdre ? Et comment améliorer la rentabilité ?*

Le fichier de départ (`Sample - Superstore.csv`) contient **9 994 lignes de ventes** correspondant à **5 009 commandes**, **793 clients** et **1 862 produits** répartis dans **3 catégories** (*Technology*, *Office Supplies*, *Furniture*) et **4 régions** américaines.

---

## 2. Comment les données ont été préparées et organisées ?
Avant de créer les graphiques, il a fallu nettoyer les données dans **Power Query** :
- Vérifier qu'il n'y avait ni valeurs manquantes ni doublons exacts (tout en conservant 8 lignes où un même produit apparaît deux fois sur une commande avec des quantités ou remises différentes).
- Corriger le format des dates et des nombres (format américain `en-US` avec un point décimal et des dates `MM/JJ/AAAA`) et uniformiser les codes postaux sur 5 chiffres.
- Créer une colonne personnalisée **`ShipDelayDays`** pour mesurer le délai de livraison en jours entre la date de commande et la date d'expédition.

Ensuite, au lieu de tout laisser dans un seul tableau géant, j'ai structuré les données en **schéma en étoile** :
- Une table centrale (**`FactSales`**) qui contient uniquement les montants, quantités, remises et identifiants.
- Cinq tables de dimensions autour d'elle (**`DimDate`**, **`DimCustomer`**, **`DimProduct`**, **`DimGeography`**, **`DimShipMode`**), reliées par des relations **1-à-plusieurs (`1:*`)**.  
Cette organisation évite de répéter les informations (comme le nom du client ou la ville) et rend les filtres Power BI fiables et rapides.

---

## 3. Comment les indicateurs (DAX) ont été calculés ?
J'ai regroupé **19 mesures DAX** dans une table dédiée `_Measures` pour calculer automatiquement :
- **La performance financière :** chiffre d'affaires (`Total Sales`), profit (`Total Profit`), taux de marge (`Profit Margin %`), panier moyen (`Average Order Value`), moyenne mensuelle (`Monthly Average Sales`) et remise moyenne (`Average Discount` — en faisant bien une moyenne et jamais une somme, car ce sont des pourcentages).
- **L'activité clients et commandes :** nombre de commandes (`DISTINCTCOUNT` sur `OrderID` pour ne pas compter deux fois une commande à plusieurs lignes) et nombre de clients (`793`).
- **L'évolution dans le temps :** ventes et profit de l'année précédente (`SAMEPERIODLASTYEAR`) et taux de croissance annuel (YoY).
- **La logistique :** délai moyen de livraison (`Avg Ship Delay (Days)`).

---

## 4. Ce que montrent les 3 pages du tableau de bord

### Page 1 — Vue générale (*Executive Overview*)
Cette page donne un résumé immédiat de la santé de l'entreprise :
- Le chiffre d'affaires total est de **2,30 M\$** pour un profit net de **286,40 K\$**, soit une marge globale de **12,47 %** (légèrement sous un objectif de **15 %** représenté sur la jauge).
- Les ventes progressent régulièrement chaque année, passant de **484 K\$** en 2014 à **733 K\$** en 2017.
- La région **West** génère le plus de ventes et de profit, suivie de **East**.

![Page 1 — Executive Overview](page1.PNG)

---

### Page 2 — Produits & Rentabilité (*Product & Profitability Analysis*)
Cette page explique *où* l'entreprise gagne ou perd de l'argent :
- Les catégories **Technology** (17,40 % de marge) et **Office Supplies** (17,04 %) génèrent **93,6 % du profit total**. À l'inverse, **Furniture** réalise 742 K\$ de ventes mais seulement **2,49 %** de marge.
- Le graphique par tranches de remise (`DiscountBand`) révèle la cause principale des pertes :
  - Sans remise (`0 %`) : **+320,99 K\$** de profit (marge **29,51 %**).
  - Remise modérée (`1–20 %`) : **+100,79 K\$** de profit (marge **11,91 %**).
  - Remise forte (`21–40 %`) : **-35,82 K\$** de perte.
  - Remise excessive (`> 40 %`) : **-99,56 K\$** de perte.

![Page 2 — Product & Profitability Analysis](page2.PNG)

---

### Page 3 — Clients & Géographie (*Customer & Geographic Analysis*)
Cette page analyse le comportement des clients, la carte des États-Unis et la livraison :
- Les **793 clients** dépensent en moyenne **2,90 K\$** au total, avec un panier moyen de **458,61 \$** par commande.
- La région **West** reste la plus rentable (**14,94 %** de marge), tandis que **Central** est la plus faible (**7,92 %**).
- Le délai moyen de livraison est de **4,0 jours** sur l'ensemble des modes d'expédition.

![Page 3 — Customer & Geographic Analysis](page3.PNG)

---

## 5. Conclusion et recommandation principale
Le tableau de bord montre que le problème de l'entreprise n'est pas un manque de ventes, mais une **politique de remises trop agressives**. En **plafonnant les remises à 20 % maximum** (en priorité sur la catégorie *Furniture* et la région *Central*), l'entreprise pourrait éliminer ses principales sources de pertes et dépasser l'objectif de **15 % de marge**.
