# 40-08 – (Optional) Reliable background delivery

Today e-mails are sent inline in the request (`MailService`). A moderator approving content
that notifies 50 watchers waits for SMTP. If SMTP fails, the e-mails are lost.

- Table `NotificationOutbox(ID, Created, TypeKey, RecipientUserId, Channel, PayloadJson, Attempts, NextAttempt, Error)`.
- `NotificationService` writes the in-app channel synchronously (it is cheap and must show
  up immediately), and writes e-mail/push deliveries to the outbox **in the same transaction** as
  the business change where possible (EF Core makes this easy in 50-x).
- `NotificationOutboxTask : IntermittentBackgroundTask` (the same infrastructure as
  `DigestSendTask`) sends in batches with retry/backoff, and logs to the event log after N failures.
- A board setting switches between inline and outbox (default: inline, the same as today).

Do this after 50-x if the transaction integration matters. Before that it can run without the
shared transaction.
