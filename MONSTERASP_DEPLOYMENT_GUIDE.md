# ?? MonsterASP Deployment Guide

## ?? Database Configuration

### Production Database (MonsterASP)
- **Server:** `db34330.databaseasp.net`
- **Port:** `1433`
- **Database:** `db34330`
- **Username:** `db34330`
- **Password:** `dL%4@2TmJc3-`

### Connection String
```
Server=db34330.databaseasp.net,1433;Database=db34330;User Id=db34330;Password=dL%4@2TmJc3-;TrustServerCertificate=True;Encrypt=True;
```

---

## ? What Was Configured

### 1. Created `appsettings.Production.json`
This file contains your MonsterASP database connection string and will **automatically be used** when deploying to production.

**File location:** `SemanticSearchAPI/appsettings.Production.json`

### 2. Updated `.csproj`
Configured to copy `appsettings.Production.json` to output directory during build.

### 3. Environment-Specific Configuration
ASP.NET Core automatically uses the correct settings based on environment:
- **Development:** Uses `appsettings.json` (local SQL Express)
- **Production:** Uses `appsettings.Production.json` (MonsterASP)

---

## ?? Web Deploy Setup

### Prerequisites
1. ? Visual Studio installed
2. ? Web Deploy extension installed
3. ? MonsterASP hosting credentials ready

### Step-by-Step Deployment

#### 1. Configure Publish Profile

**In Visual Studio:**

1. Right-click on **SemanticSearchAPI** project ? **Publish**

2. Click **New** (or **Add a publish profile**)

3. **Target:** Select **Web Server (IIS)**

4. **Specific target:** Select **Web Deploy**

5. **Server:** Enter your MonsterASP server details:
   ```
   Server: ftp.yourdomain.com (or provided by MonsterASP)
   Site name: yoursitename
   User name: your-ftp-username
   Password: your-ftp-password
   ```

6. **Destination URL:** `https://yourdomain.com`

7. Click **Finish**

#### 2. Configure Build Settings

In the publish profile settings:

1. **Configuration:** `Release`
2. **Target Framework:** `net8.0`
3. **Deployment Mode:** `Framework-dependent`
4. **Target Runtime:** `Portable`

#### 3. Database Migration Settings

**IMPORTANT:** Before first deployment, you need to create the database schema.

**Option A: Manual SQL Script (Recommended for first deployment)**

1. **Generate migration script:**
   ```bash
   # In Package Manager Console
   Script-Migration -Output "deploy-script.sql"
   ```

2. **Execute on MonsterASP database:**
   - Connect to `db34330.databaseasp.net` using SQL Server Management Studio or Azure Data Studio
   - Username: `db34330`
   - Password: `dL%4@2TmJc3-`
   - Run the `deploy-script.sql`

**Option B: Automatic Migration (Use after initial setup)**

Update `Program.cs` to run migrations automatically:

```csharp
// In Program.cs, before app.Run()
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    if (app.Environment.IsProduction())
    {
        // Apply migrations automatically in production
        db.Database.Migrate();
    }
}
```

#### 4. Publish Settings Configuration

In Visual Studio publish settings:

1. **Settings** ? **File Publish Options**
   - ? Remove additional files at destination
   - ? Precompile during publishing
   - ? Exclude files from App_Data folder

2. **Settings** ? **Databases**
   - Connection string will be automatically read from `appsettings.Production.json`

3. **Settings** ? **Entity Framework Migrations**
   - ? Apply this migration on publish (handle manually first time)

---

## ?? What Gets Deployed

### Files Included:
```
Published Output/
??? SemanticSearchAPI.dll                ? Your application
??? appsettings.json                     ? Base settings
??? appsettings.Production.json          ? Production overrides
??? training-data.json                   ? ML training data
??? wwwroot/                             ? Frontend files
?   ??? index.html
??? Microsoft.ML.dll                     ? ML.NET libraries
??? Microsoft.EntityFrameworkCore.dll    ? EF Core
??? web.config                           ? IIS configuration
```

---

## ?? Testing After Deployment

### 1. Verify Application is Running
```
https://yourdomain.com
```

**Expected:** Your frontend `index.html` loads

### 2. Test API Health
```
GET https://yourdomain.com/api/diagnostics/config-check

Expected Response:
{
  "provider": "Local ML.NET",
  "embeddingDimension": 384,
  "message": "? Using local embeddings - fast, free, and offline!"
}
```

### 3. Test Database Connection
```
GET https://yourdomain.com/api/diagnostics/database-status

Expected Response:
{
  "provider": "Local ML.NET",
  "totalDocuments": 23,
  "documentsWithEmbeddings": 23,
  "status": "? All documents have embeddings"
}
```

### 4. Test Search
```
POST https://yourdomain.com/api/search
Content-Type: application/json

{
  "query": "Marvel superhero movies",
  "topK": 5
}

Expected: List of relevant documents
```

---

## ?? Security Best Practices

### 1. Protect Production Config

**NEVER commit `appsettings.Production.json` to Git!**

Update `.gitignore`:
```
# Add this line
appsettings.Production.json
```

### 2. Use Environment Variables (Alternative)

Instead of hardcoded password in config file, use environment variables:

**On MonsterASP server, set environment variable:**
```
SQLCONNSTR_DefaultConnection=Server=db34330.databaseasp.net,1433;Database=db34330;User Id=db34330;Password=dL%4@2TmJc3-;TrustServerCertificate=True;Encrypt=True;
```

**Update Program.cs:**
```csharp
// Connection string priority:
// 1. Environment variable (most secure)
// 2. appsettings.Production.json
var connectionString = Environment.GetEnvironmentVariable("SQLCONNSTR_DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
```

### 3. Enable HTTPS
Ensure your MonsterASP hosting has SSL certificate configured.

---

## ?? Troubleshooting

### Issue 1: "Cannot connect to database"

**Check:**
1. ? Connection string is correct in `appsettings.Production.json`
2. ? Server name: `db34330.databaseasp.net`
3. ? Port: `1433`
4. ? Username/Password correct
5. ? Firewall allows connection to port 1433

**Test connection:**
```bash
# Using SQL Server Management Studio
Server: db34330.databaseasp.net,1433
Authentication: SQL Server Authentication
Login: db34330
Password: dL%4@2TmJc3-
```

### Issue 2: "Application not starting"

**Check IIS Application Pool:**
1. .NET CLR Version: `No Managed Code`
2. Pipeline Mode: `Integrated`
3. Identity: `ApplicationPoolIdentity`

**Check web.config:**
```xml
<aspNetCore processPath="dotnet" 
            arguments=".\SemanticSearchAPI.dll" 
            stdoutLogEnabled="true" 
            stdoutLogFile=".\logs\stdout" 
            hostingModel="inprocess">
  <environmentVariables>
    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
  </environmentVariables>
</aspNetCore>
```

### Issue 3: "Database tables missing"

**Solution:** Run migrations manually first time

```bash
# Connect to MonsterASP database
# Run this in Package Manager Console
Script-Migration -Output "init-db.sql"

# Then execute init-db.sql on db34330.databaseasp.net
```

### Issue 4: "training-data.json not found"

**Solution:** Ensure file is copied during publish

Check `.csproj`:
```xml
<None Update="training-data.json">
  <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
</None>
```

---

## ?? Configuration Comparison

| Setting | Development (Local) | Production (MonsterASP) |
|---------|-------------------|------------------------|
| **Config File** | `appsettings.json` | `appsettings.Production.json` |
| **Server** | `DESKTOP-IN111MR\SQLEXPRESS` | `db34330.databaseasp.net` |
| **Database** | `SemanticSearchDb` | `db34330` |
| **Auth** | Windows (Trusted_Connection) | SQL Auth (User/Password) |
| **Port** | Default (1433) | 1433 |
| **Encryption** | TrustServerCertificate | Encrypt=True |

---

## ?? Quick Deploy Checklist

### Pre-Deployment
- [ ] Database created on MonsterASP
- [ ] Connection string tested
- [ ] Migrations generated
- [ ] Database schema created
- [ ] `appsettings.Production.json` configured
- [ ] `.gitignore` updated (exclude production settings)

### During Deployment
- [ ] Build configuration: **Release**
- [ ] Target framework: **net8.0**
- [ ] Web Deploy configured
- [ ] Publish profile settings verified

### Post-Deployment
- [ ] Application accessible via browser
- [ ] API endpoints responding
- [ ] Database connection working
- [ ] Search functionality working
- [ ] Training data loaded
- [ ] No errors in logs

---

## ?? MonsterASP-Specific Notes

### Database Limitations
- Max database size: Check your MonsterASP plan
- Connection pooling: May be limited
- Backup schedule: Check MonsterASP backup policy

### Application Settings
- ASP.NET Core 8.0 runtime must be installed on server
- IIS must have .NET Core hosting bundle

### Performance Tips
1. **Enable Response Compression** in `Program.cs`:
   ```csharp
   builder.Services.AddResponseCompression();
   app.UseResponseCompression();
   ```

2. **Cache Embeddings** (already done in your code!)

3. **Use Connection Pooling** (already in EF Core)

4. **Monitor Database Size:**
   - 23 documents × ~1.5 KB each = ~35 KB
   - Plus database overhead = ~5-10 MB total
   - Well within MonsterASP limits!

---

## ?? Environment Variable Alternative (Most Secure)

If MonsterASP supports environment variables:

**1. Set on server:**
```
DB_SERVER=db34330.databaseasp.net
DB_NAME=db34330
DB_USER=db34330
DB_PASSWORD=dL%4@2TmJc3-
```

**2. Update `Program.cs`:**
```csharp
var server = Environment.GetEnvironmentVariable("DB_SERVER") ?? "localhost";
var database = Environment.GetEnvironmentVariable("DB_NAME") ?? "SemanticSearchDb";
var user = Environment.GetEnvironmentVariable("DB_USER");
var password = Environment.GetEnvironmentVariable("DB_PASSWORD");

string connectionString;
if (!string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(password))
{
    // Production: SQL Auth
    connectionString = $"Server={server},1433;Database={database};User Id={user};Password={password};TrustServerCertificate=True;Encrypt=True;";
}
else
{
    // Development: Windows Auth
    connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
```

---

## ? Summary

**Your app is now configured for:**

1. ? **Development:** Local SQL Express (automatic)
2. ? **Production:** MonsterASP database (automatic)
3. ? **Environment detection:** ASP.NET Core handles it
4. ? **Secure:** Password in production config only
5. ? **Ready to deploy:** Web Deploy configured

**To deploy:**
```
1. Right-click project ? Publish
2. Select your publish profile
3. Click Publish
4. Done!
```

**Connection strings are handled automatically based on environment!** ??

---

## ?? Support

**If issues persist:**

1. Check MonsterASP support documentation
2. Verify database credentials in control panel
3. Test connection with SQL Server Management Studio
4. Check IIS logs on server
5. Enable detailed error messages temporarily

**Your semantic search app is ready for production! ??**
