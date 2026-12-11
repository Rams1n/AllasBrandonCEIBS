# InventoryMvcApp – Campus Equipment Inventory & Borrowing System

ASP.NET Core MVC (.NET 8) + EF Core (SQLite) + Bootstrap 5.

## 1. Run it locally
```bash
dotnet tool install --global dotnet-ef        # once
dotnet restore
dotnet ef migrations add InitialCreate        # generates /Migrations (empty DB, 0 records)
dotnet ef database update                     # creates inventory.db
dotnet run
```
(Program.cs also applies migrations automatically on startup.)
If you use .NET 9/10, change `TargetFramework` in the .csproj and the two EF Core package versions to match (e.g. 9.0.x).

Add data in this order: Categories -> Equipments -> Borrowers -> Borrow Records.

## 2. Features checklist (for screenshots)
- Create / Read / Update / Delete: Equipments, Categories, Borrowers
- Search/Filter: Equipments by ItemName/AssetTag + Category (server-side LINQ)
- Stock validation: try borrowing more than AvailableStock, or an item marked Under Repair
- Borrow -> AvailableStock deducted; "Return Item" -> AvailableStock restored

## 3. GitHub workflow (replace LastName / First with yours)
```bash
# Step 1: create PUBLIC repo on GitHub named LastNameFirstNameCEIBS (e.g. SeverinoBedisCEIBS)

# Step 2: main branch + initial commit
dotnet new mvc -o InventoryMvcApp          # scaffold (or use this project's files)
cd InventoryMvcApp
dotnet new gitignore
git init
git branch -M main
git add .
git commit -m "Initial commit"
git remote add origin https://github.com/<username>/LastNameFirstNameCEIBS.git
git push -u origin main

# Step 3: feature branch (build models, migrations, controllers, views here)
git checkout -b LastNameFirst              # e.g. BedisSeverino
git add . && git commit -m "Add models, migrations, controllers, views"
git push -u origin LastNameFirst

# Step 4: deliberate conflict – edit the SAME line in Views/Shared/_Layout.cshtml
#   (the navbar brand text or the footer) differently on each branch
#   on LastNameFirst:
#     change the footer text, then:  git commit -am "Footer text (feature)"
git checkout main
#     change the SAME footer line differently, then:  git commit -am "Footer text (main)"

# Step 5: merge + resolve
git merge LastNameFirst                    # CONFLICT
#   open Views/Shared/_Layout.cshtml, keep the final text, delete <<<<<<< ======= >>>>>>>
git add Views/Shared/_Layout.cshtml
git commit -m "Resolve merge conflict in _Layout.cshtml"
git push origin main
```

## 4. Screenshots required
Models, DbContext, Controllers, Razor Views (source) · browser: Create, Read, Search/Filter,
Update, Delete, Stock Validation, Return Item · GitHub branches · merge conflict resolution.
