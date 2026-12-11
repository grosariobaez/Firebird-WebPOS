# IXU 9073: release preparation
Source baseline main@49d4314 (IXU 1.0.5). E34 local changes are NOT in this branch.
Configured site: FiscalMappings.PricesExcludeItbisConfirmed=false, AllowedHeaderStatuses=["PEN","EMI"].
Migration: docs/IXU_9073_SQL_CAMBIO_REVISAR.sql, add EFE->01, allow taxMode=1, retain payment/detail/header transactional order and SourceMap.
Before production: merge this branch with any local E34 work, run dotnet restore/build/test -c Release, test SQL against QA and validate contract, back up service binaries, config, DPAPI context, stored SQL procedure and mapping, and check existing Outbox/checkpoint.
Production: stop ONLY IXU, apply verified migration, deploy verified service (without overwriting local appsettings or Outbox), start IXU, verify 9073 and subsequent records in SourceMap and Header/Payment/Detail; confirm WebPOS final processing; rollback to backups if needed. Never delete SourceMap, Outbox or checkpoint.
No compilation or live deployment has been executed by this change.
