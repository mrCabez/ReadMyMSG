# Security policy

ReadMyMSG opens e-mail messages and attachments that may come from unknown senders, so security problems
are taken seriously.

## Reporting a vulnerability

**Please do not open a public issue for a security problem.** Report it privately instead:

1. Open the **Security** tab of this repository.
2. Click **Report a vulnerability** and describe the problem.

The report is visible only to the maintainer until a fix is published.

Please include:

- the ReadMyMSG version and the operating system;
- what an attacker can do, and the steps to reproduce it;
- a **minimal test message made for the purpose**. Never send real e-mails: they contain personal data.

## What to expect

ReadMyMSG is maintained by volunteers in their free time. You will normally receive an answer within
**7 days**. When the problem is confirmed, a fixed version is published as soon as possible, and the
report is made public afterwards, with credit to you if you wish.

## Supported versions

Only the latest published version receives security fixes.

## Scope

Examples of problems we want to know about:

- a message that runs scripts or code, or reads or writes files on the computer;
- a message that makes the program connect to the Internet without the user's consent
  (for example external images loaded although they are blocked);
- a way to open a dangerous attachment without the warning;
- a message that changes the header of a printed or exported PDF;
- a message that makes the program freeze or use all the memory.

Problems in the components used to show messages (Microsoft Edge WebView2, WebKitGTK, WKWebView) should
also be reported to their makers; tell us anyway if ReadMyMSG can protect against them.
