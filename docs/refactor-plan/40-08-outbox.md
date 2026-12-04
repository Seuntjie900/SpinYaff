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

## Implementation notes

**Deferred: not implemented in workstream 40.**

**Why**:
- The part is optional. The plan itself recommends doing it after 50-x, so the outbox can be written in the same
  transaction as the business change.
- Without that, it would add a table and a migration (`Migration1013`) for a feature that is off by default
  (inline sending is the default and today's behaviour). The schema would likely change again with EF Core in 50-x.
- 40-04 to 40-07 already removed the worst part of the problem: one SMTP failure no longer stops the other
  channels, because each channel's error is logged and counted in `NotificationResult.Failures`. The watch, moderator
  and admin mails are sent as one `SendAllAsync` batch per request.

**How it fits on the pipeline later** (nothing in 40 has to change for it):
- Keep the in-app channel inline.
- Register an outbox channel for `Email` and `Push` in place of `EmailChannel` / `PushChannel` when the board
  setting is on.
  - It renders each delivery at enqueue time: the `MimeMessage` (template, language and subject resolved, as
    `EmailChannel` does today) and the `PushNotification` (including `NotificationRequest.PushContent`, which is a
    delegate and can't be stored).
  - It stores the result in `NotificationOutbox(ID, Created, TypeKey, RecipientUserId, Channel, PayloadJson,
    Attempts, NextAttempt, Error)`, as `MimeMessage.WriteTo` bytes or push JSON.
- `NotificationOutboxTask : IntermittentBackgroundTask`, like `DigestSendTask`, sends with retry and backoff, and
  logs to the event log after N attempts.
- `NotificationRequest.ThrowOnFailure` requests (verification, password reset, new account) must keep going
  inline, because their callers handle the error.
