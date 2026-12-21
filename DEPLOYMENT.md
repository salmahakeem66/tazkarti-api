# Deploying Tazkarti (free hosting)

This puts Tazkarti online with a permanent link you can share:

| Part | Where | Cost |
|---|---|---|
| Database | Azure SQL Database, free offer | Free (auto-pauses if the monthly free limit is reached) |
| API | Azure App Service, Free (F1) tier, Windows, .NET 10 | Free |
| Website | Netlify | Free |

The website forwards every `/api/...` request to the Azure API (see `tazkarti-web/public/_redirects`), so the browser only ever talks to the Netlify address and no CORS setup is needed.

> **Free-tier limits:** the API sleeps after a while without visitors, so the first visit can take 20–60 seconds to wake it up. The Free tier also has a daily CPU allowance. That's fine for a project demo.

---

## Step 0: Push both projects to GitHub

The brief requires two separate repositories, and Netlify can deploy straight from GitHub.

1. On github.com, create two **empty** repositories, for example `tazkarti-api` and `tazkarti-web`. Don't add a README; both projects already have one.
2. In a terminal, in the `Tazkarti.Api` folder:
   ```powershell
   git add -A
   git commit -m "Tazkarti API"
   git branch -M main
   git remote add origin https://github.com/YOUR-USERNAME/tazkarti-api.git
   git push -u origin main
   ```
3. Same in the `tazkarti-web` folder, with the `tazkarti-web` repository URL.

Secrets are safe: `appsettings.Development.json` is git-ignored, and the JWT key and admin password live in .NET User Secrets, which are stored outside the project folder.

---

## Step 1: Create a free Azure account

Sign up at azure.microsoft.com (the free account). Azure usually asks for a card to verify your identity; the free services below don't charge it.

---

## Step 2: Create the database (Azure SQL, free offer)

1. In the Azure portal, search **SQL databases**, then **Create**.
2. At the top, click **Apply offer** on the "free" banner. The cost summary should show **$0**.
3. **Resource group:** create a new one called `tazkarti`.
4. **Database name:** `TazkartiDb`.
5. **Server:** **Create new**.
   - Server name, e.g. `tazkarti-sql-heba`. It must be unique.
   - Location: the same region you'll use for the API, e.g. West Europe or France Central.
   - Authentication: **Use SQL authentication**. Choose an admin login and a strong password, and **write them down**.
6. **Behavior when free limit reached:** **Auto-pause the database until next month**. This guarantees you're never charged.
7. **Networking** tab: set **Allow Azure services and resources to access this server** to **Yes**.
8. **Review + create**, then **Create**.
9. When it's done, open the database, then **Settings → Connection strings → ADO.NET (SQL authentication)**. Copy it, replace `{your_password}` with your password, and change `Connection Timeout=30` to `Connection Timeout=60`. The free database can take a moment to wake up.

---

## Step 3: Create the API web app (App Service F1)

1. In the portal, search **App Services**, then **Create → Web App**.
2. **Resource group:** `tazkarti`.
3. **Name:** e.g. `tazkarti-api-heba`.
4. **Publish:** Code. **Runtime stack:** **.NET 10 (LTS)**. **Operating System:** **Windows**.
5. **Region:** the same as the database.
6. **Pricing plan:** create a new plan and choose **Free F1**.
7. **Review + create**, then **Create**.
8. Open the app and copy its **Default domain**, e.g. `tazkarti-api-heba-xxxx.westeurope-01.azurewebsites.net`. You'll need it for Netlify.

### Settings (environment variables)

Open the web app, then **Settings → Environment variables**, and add these **App settings**:

| Name | Value |
|---|---|
| `ConnectionStrings__TazkartiDb` | the connection string from Step 2.9 |
| `Jwt__SigningKey` | a long random secret (see below) |
| `AdminBootstrap__Email` | the admin email you want to sign in with |
| `AdminBootstrap__Password` | a strong admin password (8+ characters, an uppercase letter and a digit) |
| `Database__MigrateOnStartup` | `true` |
| `SampleData__Seed` | `true` |

To generate a JWT secret, run this in PowerShell and paste the output:

```powershell
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)
```

Click **Apply** and confirm. The app restarts with the new settings.

The double underscore (`__`) is how Azure writes nested settings such as `Jwt:SigningKey`.

---

## Step 4: Publish the API

From the `Tazkarti.Api` folder:

```powershell
dotnet publish -c Release -o bin\publish
Compress-Archive -Path bin\publish\* -DestinationPath bin\publish.zip -Force
```

Then upload the result using **one** of these options:

- **VS Code (easiest):** install the **Azure App Service** extension and sign in. Right-click the `bin\publish` folder, choose **Deploy to Web App...** and pick your app.
- **Azure CLI:** `az login`, then
  `az webapp deploy --resource-group tazkarti --name tazkarti-api-heba --src-path bin\publish.zip --type zip`

**Check it worked:** open `https://YOUR-API-DOMAIN/api/events` in a browser. After a short wait you should see JSON listing the sample events. On first start the API creates the database tables, the admin account and the sample events.

Both live under `bin`, which git already ignores.

---

## Step 5: Put the website on Netlify

1. In `tazkarti-web/public/_redirects`, replace `YOUR-API-ADDRESS.azurewebsites.net` with your API's default domain from Step 3.8. Commit and push:
   ```powershell
   git add public/_redirects
   git commit -m "Point the API proxy at Azure"
   git push
   ```
2. Sign in at netlify.com with GitHub, then **Add new site → Import an existing project → GitHub**, and choose `tazkarti-web`.
3. Build settings:
   - Build command: `npm run build`
   - Publish directory: `dist`
4. **Deploy**. Netlify gives you a link like `https://something.netlify.app`. Under **Site configuration → Change site name** you can make it e.g. `https://tazkarti-heba.netlify.app`.

**No GitHub yet?** Run `npm.cmd run build` locally and drag the `dist` folder onto app.netlify.com/drop. The `_redirects` file is copied into `dist` automatically.

---

## Step 6: Test the live site

1. Open your Netlify link. The events should load, though the first load may be slow while Azure wakes up.
2. Register a client account, book seats, pay with `4242 4242 4242 4242`, and view the tickets.
3. Sign in with the admin email and password from Step 3 and open **Sales**.

That Netlify link is the one to share.

---

## Updating later

- **API change:** run `dotnet publish` and the zip step again, then redeploy (Step 4). New migrations apply automatically on startup.
- **Website change:** `git push`. Netlify rebuilds by itself.

## Troubleshooting

| Problem | Fix |
|---|---|
| Website loads but events never appear | Check `public/_redirects` has the exact API domain, then redeploy the site. Open `https://YOUR-API-DOMAIN/api/events` directly to see whether the API itself works. |
| API shows "HTTP Error 500.30" | A setting is missing or wrong, usually the connection string or `Jwt__SigningKey`. Open **Log stream** on the web app to see the exact error. |
| "Cannot open server" / login failed for the database | Check the password in the connection string, and that **Allow Azure services** is **Yes** under the SQL server's **Networking**. |
| First request very slow | Normal on the free tier. Azure and the database wake up on the first visit. |
| Admin can't sign in | Both `AdminBootstrap__Email` and `AdminBootstrap__Password` must be set; restart the web app after changing them. |
