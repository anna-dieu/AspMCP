# GitHub Actions + Azure Deployment Setup Guide

## Prerequisites
- Azure Account with active subscription
- GitHub repository 
- Local repository ready for push

## Step-by-Step Setup

### 1. Create Azure Resources (Manual via Portal)

#### Option A: Azure App Service
1. Go to [Azure Portal](https://portal.azure.com)
2. Create **App Service**:
   - Resource Group: `ServerMCP-rg`
   - Name: `servermcp-webapp` (globally unique)
   - Runtime: `.NET 9` on Linux
   - Plan: F1 Free or B1 Basic (depending on quota)
   - Region: East US

#### Option B: Azure Container Instance (Alternative)
1. Create **Container Instance**:
   - Resource Group: `ServerMCP-rg`
   - Name: `servermcp-container`
   - Image: Will be set by GitHub Actions
   - OS: Linux
   - Size: 1 vCPU, 1.5 GB memory

### 2. Configure GitHub Secrets

#### For App Service Deployment:
1. In Azure Portal, go to your App Service
2. Navigate to **Deployment Center**
3. Download **Publish Profile**
4. In GitHub repository, go to **Settings > Secrets and Variables > Actions**
5. Add secret: `AZURE_WEBAPP_PUBLISH_PROFILE` = (paste publish profile content)

#### For Container Deployment (Alternative):
Add these secrets in GitHub:
- `AZURE_CLIENT_ID` = Azure Service Principal Client ID  
- `AZURE_CLIENT_SECRET` = Azure Service Principal Secret
- `AZURE_TENANT_ID` = Azure Tenant ID

### 3. GitHub Repository Setup

1. **Initialize repository** (if not done):
   ```bash
   git init
   git add .
   git commit -m "Initial commit"
   ```

2. **Add GitHub remote**:
   ```bash
   git remote add origin https://github.com/YOUR_USERNAME/AspMCP.git
   git branch -M main
   ```

3. **Push to GitHub**:
   ```bash
   git push -u origin main
   ```

### 4. Workflow Files Created

✅ **App Service Deployment**: `.github/workflows/azure-deploy.yml`
✅ **Container Deployment**: `.github/workflows/docker-deploy.yml`

Choose one workflow based on your Azure setup preference.

### 5. Testing the Pipeline

1. Make any code change
2. Commit and push to main branch
3. Check GitHub Actions tab for workflow execution
4. Verify deployment in Azure Portal

### 6. Environment Variables (Production)

Your app is configured with:
- **Database**: SQLite (persistent in Azure)
- **Environment**: Production
- **Static Files**: Enabled (serves index.html)
- **CORS**: Configured for Azure

## Workflow Features

### App Service Workflow (`azure-deploy.yml`):
- ✅ Builds .NET 9 application
- ✅ Runs tests
- ✅ Creates deployment artifact
- ✅ Deploys to Azure App Service
- ✅ Supports staging slots

### Container Workflow (`docker-deploy.yml`):
- ✅ Builds Docker image  
- ✅ Pushes to GitHub Container Registry
- ✅ Deploys to Azure Container Instance
- ✅ Automatic container updates

## Next Steps

1. **Complete Azure setup** manually via portal
2. **Configure GitHub secrets** with Azure credentials
3. **Push repository** to GitHub
4. **Watch automatic deployment** in GitHub Actions
5. **Access your app** at Azure-provided URL

Your application will be available at:
- **App Service**: `https://servermcp-webapp.azurewebsites.net`
- **Container Instance**: `https://servermcp-app.eastus.azurecontainer.io`