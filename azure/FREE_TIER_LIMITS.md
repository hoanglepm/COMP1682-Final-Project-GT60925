# Azure Free Tier Limits — SecurePR AI

## Services in Use

### Azure App Service — Free F1 (Backend)
| Limit | Value |
|-------|-------|
| Compute | 60 CPU minutes / day |
| RAM | 1 GB shared |
| Storage | 1 GB |
| Custom domain | No (`.azurewebsites.net` only) |
| SSL / TLS | No custom SSL; built-in HTTPS on `azurewebsites.net` works |
| Always-on | **Disabled** — app sleeps after ~20 min idle; cold start ~5–10 s |
| Instances | 1 shared |
| Deployment slots | 0 |
| SLA | None |

**Impact:** Cold starts and 60 CPU min/day cap make F1 suitable only for demos and dev. Under active use the CPU cap is reached quickly.

### Azure Static Web Apps — Free (Frontend)
| Limit | Value |
|-------|-------|
| Bandwidth | 100 GB / month |
| Storage | 0.5 GB |
| Custom domains | 2 |
| Managed SSL | Yes (free Let's Encrypt) |
| Auth providers | Azure AD, GitHub, Twitter (built-in) |
| API backend | Azure Functions (not used here) |
| SLA | 99.95% |

**Impact:** Generous for a frontend-only workload. Realistically no limit hit at team scale.

### Azure Entra ID (Azure AD) — Free
| Limit | Value |
|-------|-------|
| Objects (users, groups) | 500,000 |
| SSO apps | Unlimited |
| MFA | Available via Security Defaults |
| Conditional Access | Not included (requires P1) |
| App roles / Groups-based access | Requires P1 for group-claim filtering |

**Impact:** Free tier is fully sufficient for SSO. Role-based access via Azure AD groups needs P1 ($6/user/mo).

---

## Recommended Upgrade Path

| When | Upgrade to | Why | Cost |
|------|-----------|-----|------|
| Daily active use | App Service **B1** | Always-on, 1 dedicated core, 1.75 GB RAM, custom domain + SSL | ~$13/mo |
| Secrets management | **Azure Key Vault** (Standard) | Store API keys / client secrets securely, Key Vault references in App Service | ~$0.03/10k ops |
| Team > 5 users needing RBAC | **Entra ID P1** | Conditional Access, group-based app roles, sign-in risk policies | $6/user/mo |
| High availability | App Service **S1** + deployment slot | Blue/green deploy, auto-scale | ~$73/mo |

---

## SQLite on Azure App Service

The app uses SQLite (`sql.js` / file-based) for jobs, repos, and RAG store.

**Problem on App Service Free:** The file system on F1 is local to the instance. If Azure recycles the app (which it does on idle), the SQLite files persist on the mounted local drive (`/home/data/`) only if you use **Azure Storage mount** or the persistent `/home` path.

**Mitigation (Free tier):**
- Set `JOBS_DB_PATH=/home/data/jobs.db`, `REPOS_DB_PATH=/home/data/repos.db`, `RAG_DB_PATH=/home/data/rag.db` in App Service settings.
- `/home` is persisted across restarts on App Service (backed by Azure Files).
- Do **not** use the temp path `/tmp` — it is ephemeral.

**Long-term:** Migrate to Azure SQL (Basic ~$5/mo) or PostgreSQL Flexible Server for multi-instance support.
