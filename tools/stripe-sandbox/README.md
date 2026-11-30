# Local Stripe sandbox tools

These files configure and check the C# backend locally. They never deploy, publish a release, or store secrets in Git.

## 1. Create the private settings file

Copy `local-settings.example.json` to `local-settings.private.json` in this directory. The private filename is ignored by Git. Use an independent local MySQL schema, a JWT secret of at least 32 bytes, a Stripe test key, and the secret issued by the webhook endpoint you are actually using.

The Stripe CLI listener and a Stripe Dashboard webhook have different `whsec_` secrets. Do not interchange them.

## 2. Load .NET User Secrets

From the repository root:

```powershell
.\tools\stripe-sandbox\set-local-secrets.ps1 -SettingsFile .\tools\stripe-sandbox\local-settings.private.json
```

The script validates the sandbox prefixes and stores the values through .NET User Secrets without printing them.

## 3. Forward local webhook events

With the API running on port 5080, start Stripe CLI separately:

```powershell
stripe listen --events checkout.session.completed,checkout.session.async_payment_succeeded,checkout.session.async_payment_failed,checkout.session.expired,invoice.paid,invoice.payment_failed,customer.subscription.updated,customer.subscription.deleted --forward-to http://localhost:5080/api/v1/stripe/webhook
```

Put the listener's displayed `whsec_` value in the private settings file and load it again. Do not commit CLI output or event payloads.

## 4. Check the local API surface

```powershell
.\tools\stripe-sandbox\verify-local-api.ps1
```

This read-only probe checks `/health`, the three plans, and the webhook path in OpenAPI. A complete payment still requires a test checkout and Stripe test card; no real payment is accepted by the adapter.
