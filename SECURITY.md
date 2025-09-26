# Security Configuration Guide

## Overview
This repository has been configured to keep sensitive information (API keys) out of source control for security.

## Local Development Setup

1. **Copy the environment template**:
   ```bash
   cp .env.example .env
   ```

2. **Fill in your actual API keys** in the `.env` file:
   ```
   AI__ApiKey=your-actual-azure-openai-api-key
   ```

3. **Configure your development environment**:
   - The `.env` file is automatically ignored by git
   - API keys are loaded from environment variables
   - Configuration follows the ASP.NET Core hierarchy

## Azure Production Deployment

### Option 1: App Service Configuration
1. Go to your Azure App Service
2. Navigate to **Settings > Configuration**
3. Add these **Application Settings**:
   - `AI__ApiKey` = `your-azure-openai-api-key`

### Option 2: GitHub Secrets (for CI/CD)
1. Go to your GitHub repository
2. Navigate to **Settings > Secrets and Variables > Actions**
3. Add repository secrets:
   - `AZURE_OPENAI_API_KEY` = `your-azure-openai-api-key`
   - `AZURE_WEBAPP_PUBLISH_PROFILE` = (download from Azure App Service)

## Configuration Hierarchy

ASP.NET Core loads configuration in this order:
1. `appsettings.json`
2. `appsettings.{Environment}.json`
3. **Environment Variables** (highest priority)

## Security Best Practices

✅ **API keys removed** from source control  
✅ **Environment variables** used for secrets  
✅ **GitHub push protection** prevents accidental commits  
✅ **Production configs** separate from development  
✅ **Automated deployments** with secure credential management  

## Environment Variable Format

For nested JSON configuration like:
```json
{
  "AI": {
    "ApiKey": "value"
  }
}
```

Use double underscore in environment variables:
```
AI__ApiKey=value
```