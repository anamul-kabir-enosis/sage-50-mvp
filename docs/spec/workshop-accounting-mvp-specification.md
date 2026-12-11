# Workshop Accounting MVP

Version 2.1 · Standalone technical specification

## Objective

A trainee starts with an empty local installation and completes a basic accounting workflow in a new desktop codebase. They create and open a company, create a customer and vendor, create an inventory item supplied by that vendor, enter a customer sales invoice for the item, and find and reopen the invoice. The trainee can follow the same action across native UI, managed UI, persistence, posting, and back to the invoice window.

This document defines the first-build scope, module boundaries, and acceptance criteria. Use the included fictional data and create the application, schema, resources, and tests from scratch.

## Reference workflow

1. Create **Alder Workshop**, with company code **ALDER** and an opening date of **2026-01-01**. Confirm the company opens, then close and reopen it from the company selector.
2. Create customer **C100 / Finch Studio** with billing address **18 Meadow Way** and **Net 30** terms. Create vendor **V200 / Kite Supply** with an email address and **Net 15** terms.
3. Create stock item **P300 / Poster Board**, select **V200** as its primary vendor, and enter a selling price of **12.50**, standard cost of **5.00**, and opening quantity of **10**.
4. Enter sales invoice **SI-1001** dated **2026-03-05** for **C100**, with **2 × P300**. The preview shows **25.00** and a due date of **2026-04-04**. Save and post.
5. Close the invoice and restart the app. Open **ALDER**, filter the invoice list, and open **SI-1001**. The document shows the saved customer, due date, item, quantities, price and total, and on-hand quantity is **8**. The vendor is visible in item maintenance.

Use this workflow as the end-to-end acceptance fixture. All names, account definitions, data, and application assets are created for this application.

## Company lifecycle

| ID | Requirement |
| --- | --- |
| CO-01 | Start at a company chooser with **Create company**, **Open company**, and **Exit**. Creating a company collects display name, a unique company code, and the first posting date. Trim the name, and normalize the company code to uppercase ASCII. A code is 3–16 characters, begins with a letter, and uses letters and digits. Display a review step before creating. Cancellation leaves the list and open session as they were. |
| CO-02 | On Finish, provision an isolated PostgreSQL database, install the schema and starter chart, initialize the accounting settings, and register the company in the local catalog. Display it only when provisioning succeeds. A recoverable failure leaves the code available for retry. On success, run the same Open operation used by the chooser. |
| CO-03 | Open by catalog identity. Validate availability, access and schema compatibility, acquire company access, and load the company profile, accounting settings, and account mappings. Publish the new session and enable company commands only after both native and managed access are ready. |
| CO-04 | Scope all master data, invoices, balances and queries to the active company. Company B can reuse Company A’s business identifiers. Invalidate old company windows, selections and callbacks on close or switch. |
| CO-05 | Close Company, Switch Company and Exit use the same pre-close checks. Resolve unsaved work and allow a critical write to finish before teardown. On a successful close, release company resources, return to the company chooser, and leave the desktop process ready to open another company. Exit shuts down the process after the close completes. |
| CO-06 | A cancelled or rejected switch preserves the active company. Preflight the target before closing the current company. If the target fails during full open after the old session has closed, attempt to reopen the prior company with a fresh session. If that also fails, return to the chooser and report the error. |

### Company lifecycle and ordering

| Operation | Ordered behavior |
| --- | --- |
| **Start** | Start the managed launcher on the desktop UI thread, initialize COM as a single-threaded apartment, and start the native shell through C++/CLI. Load the application-level company catalog and present the chooser. Keep company commands disabled until a company session is ready. |
| **Create** | Validate and confirm the wizard input, reserve the company code, and provision a database using a setup connection. Apply the schema, company profile, posting start date and default account mappings. Seed Accounts Receivable, Sales, Inventory, Cost of Goods Sold and Opening Balance. Mark the catalog entry ready after validation and release the setup connection. Open the company with its normal runtime access. |
| **Open** | Resolve the selected catalog entry to its database. Check permissions, connectivity and supported schema version. Acquire a company access lease compatible with other normal sessions. Initialize the native ADO/ODBC and managed Npgsql paths for that company. Load the company profile, first posting date, chart mappings and defaults used by editors. Once all steps succeed, publish the new session token, notify native and managed views, set the window title and enable company commands. If a step fails, unwind any acquired connections, lease and temporary state before returning the error. |
| **Close** | Ask affected editors to resolve unsaved changes before destroying any window. Master forms offer Save, Discard and Cancel. An unsaved invoice offers an explicit Post and Continue, Discard or Cancel. A rejected save or post, or cancellation, leaves the session open and preserves unsaved values. Once accepted, block new company operations, let a critical transaction finish, and cancel outstanding reads. Notify views and detach subscriptions before closing company windows. Dispose company recordsets and managed query resources, close or return company connections through their respective providers, release the company access lease, clear cached company data and invalidate the session token. Reset the title and commands, then show the chooser. |
| **Switch** | Preflight the destination while the current company is active. Run Close for the current company, then Open for the destination. Editors and list rows belong to the session in which they were created. If the destination fails after teardown, restore the prior company using Open with a fresh token, or return to the chooser if recovery fails. |
| **Exit** | Execute the same Close operation for an active company. After closing, release the application-wide catalog resources and COM class factory, then shut down the desktop host. A cancelled Close leaves the process running. |

Use explicit session states for **No company**, **Opening**, **Ready** and **Closing**. Only **Ready** may start company edits and searches. Multiple application instances can hold normal company access concurrently. The posting transaction and database locks serialize conflicting writes. A company session ends independently of the desktop process.

## Master records

| ID | Requirement |
| --- | --- |
| MD-01 | **Customer** uses a managed maintenance form with code, name, optional email, one required billing address, payment terms in days, and active status. Create, search, reopen and edit the record. A new customer defaults to active and Net 30. |
| MD-02 | **Vendor** uses a managed maintenance form with code, name, optional email and address, payment terms in days, and active status. Create, search, reopen and edit the record. A new vendor defaults to active and Net 15. Saving a vendor makes it available to item setup. |
| MD-03 | **Stock item** uses a native maintenance dialog with code, description, optional primary vendor, selling price, standard unit cost, opening quantity, and active status. A newly saved item can be selected on a new invoice. Opening quantity is a whole number of zero or more. Positive opening quantity creates a stock movement and balanced opening-stock journal entry at the standard cost. Later item edits preserve those opening entries. |
| MD-04 | Codes are trimmed, uppercased and unique within each record type and company. Accept 1–20 ASCII letters, digits, and hyphens. A code is fixed after first save. Names and descriptions must be nonblank. Terms are whole days from 0 to 365. Prices and costs are positive decimals with no more than two decimal places. Validation identifies the field, preserves entered values and commits nothing. |
| MD-05 | Only active customers and items are selectable on new invoices. Item setup can select an active vendor from the same company and permits an empty vendor. Deactivation preserves historical links and the ability to reopen saved documents. An item already linked to a vendor can display the historical link after the vendor is deactivated. |

## Sales invoice and posting

| ID | Requirement |
| --- | --- |
| IN-01 | A native **New sales invoice** task provides customer selection, reference, posting date, billing address, terms, due date and a line grid. Selecting a customer copies the billing address and payment terms. Add and remove lines before posting. Selecting an item copies its description and selling price. Quantity is a positive whole number. A draft is local to its editor until it is posted. |
| IN-02 | Require an active customer, a nonblank reference of at most 30 characters, a posting date on or after the company opening date, and at least one valid line. Calculate each line as quantity × unit price and the invoice as the sum of lines. Calculate due date as posting date plus terms days. Use USD, exact decimal money and two decimal places. This training slice uses tax-free credit sales and a standard item cost. |
| IN-03 | Normalize the reference for comparison by trimming and converting ASCII letters to uppercase. Reject the same reference for the same customer in a company. For the same reference on a different customer, show a confirmation and allow posting when the user continues. Retain an immutable invoice key so the list can reopen the correct document when references match. |
| IN-04 | **Save and post** rechecks customer and item availability and sufficient stock. Aggregate quantities across lines for the same item. In one transaction save the header and lines, reduce stock, record stock movements, and post balanced entries to Accounts Receivable, Sales, Cost of Goods Sold and Inventory. Persist billing address, terms, item description, unit selling price and unit cost as invoice snapshots. |
| IN-05 | If validation, a write, or commit fails before the server commits, leave all balances and saved records as they were and retain the form for correction or retry. Use a unique save operation ID so double-clicks or a retry after an uncertain response can resolve to the same invoice. With competing saves, recheck stock and uniqueness inside the transaction and show a clear conflict to the losing editor. |
| IN-06 | Reopening a posted invoice shows its persisted details in view mode using the native invoice window. A later rename, price change, or deactivation of master data preserves the posted snapshots. The vendor serves item setup. The sales invoice creates a customer receivable. |

## Invoice access

| ID | Requirement |
| --- | --- |
| AC-01 | Open a managed invoice list scoped to the active company. Provide reference, customer, and inclusive posting-date range filters, which combine when supplied. Match reference exactly after normalization. Initially show all posted invoices for that company. Display date, reference, customer, total and status. Sort newest date first, then reference and immutable key for ties. |
| AC-02 | Double-click or choose **Open** to send the selected immutable key and company session identity across the native-managed boundary. Reload the invoice and its lines from storage. A missing or stale selection produces a message and refreshes the list. The list displays an empty state when filters find nothing. |
| AC-03 | Provide a read-only accounting view with the journal lines for the selected invoice and the affected stock balance. The view gives the evaluator a way to confirm posting without inspecting the database directly. Account IDs and labels are original. |

## Acceptance criteria

| Test | Steps and expected result | Requirements |
| --- | --- | --- |
| T01 · Create and open | Run from an empty application catalog. Cancel one creation and verify no company appears. Create ALDER, confirm it opens, close, restart, and reopen it. Verify the starter chart and active-company title. Reject a duplicate code with different casing. | CO-01, CO-02, CO-03 |
| T02 · Provisioning and session errors | In a disposable fixture, interrupt provisioning after the database is created and before it becomes ready. Confirm it is absent from the chooser and retry the same company code successfully. Attempt to open an unavailable or incompatible company. Verify the active session and unsaved editor behavior. | CO-02, CO-03 |
| T03 · Master creation and validation | Create C100, V200, and P300 as in the reference workflow. Reopen each, verify its values, and confirm that item maintenance displays V200. Try a duplicate code and invalid terms, price, or quantity. Verify field feedback and unchanged saved data. | MD-01, MD-02, MD-03, MD-04 |
| T04 · Save and post | Save SI-1001. Verify 25.00 receivable, 8 units remaining, and the due date 2026-04-04. Isolate the invoice journal from opening stock. Its totals are debit AR 25.00, credit Sales 25.00, debit Cost of Goods Sold 10.00 and credit Inventory 10.00. Opening stock when P300 was created was debit Inventory 50.00 and credit Opening Balance 50.00. | MD-03, IN-01, IN-02, IN-04, AC-03 |
| T05 · Validation and duplicate references | Reject missing customer, blank reference, no valid lines, an invalid date, and demand above stock including across two lines for P300. Reject SI-1001 for C100 a second time. For a second active customer using SI-1001 with sufficient stock, verify both cancellation and explicit confirmation and confirm that each list row opens its own invoice. | IN-01, IN-02, IN-03, IN-04, AC-02 |
| T06 · Rollback, retry and competing saves | Inject failure after a stock write and before commit. Verify invoice, movements, and journal are absent and quantity unchanged. Retry a completed operation ID and confirm a single invoice and posting. In two open app instances, race two valid requests that together exceed stock. Exactly one commits and the other shows a conflict. | IN-04, IN-05 |
| T07 · Filter, reopen and preserve history | Restart, reopen ALDER, and find SI-1001 by reference, customer and inclusive date filters. Open it, verify all lines and snapshots, and check the empty result case. Rename or deactivate C100 and P300, then verify that saved data can be opened and inactive records are unavailable for new invoice selection. Deactivate V200 and verify that a new item cannot select it. | MD-05, IN-06, AC-01, AC-02, AC-03 |
| T08 · Company isolation | Create Birch Workshop (BIRCH) with the same customer, vendor, item codes and invoice reference. Post one unit priced at 18.00 so the second company has a different invoice total. Verify that search, posting, balances, and reopened invoices follow the current company. Attempt to use a stale selection after switching. It cannot open an invoice in the other company. | CO-04, AC-01, AC-02 |
| T09 · Company close and switch | With unsaved master and invoice editors, cancel a close and verify the same company and edits remain. Reject a save and verify that close stops. Start a controlled posting operation, request close, and verify teardown waits for the write outcome. Complete Close Company and check that native and managed views, connections and the access lease are released, the old session token fails, and the chooser is usable. Switch to BIRCH, then simulate a late open failure and verify recovery using a fresh session. Exercise Exit after a successful close. | CO-03, CO-04, CO-05, CO-06 |
| T10 · Technology and architecture | Build Debug/x86 and Release/x86 with MSBuild from clean inputs. In a mixed-mode debugger, trace managed launcher → C++/CLI → MFC, MFC → WinForms, and WinForms list → native invoice reload. Activate the COM service through the native caller and verify factory revocation on exit. Verify native ADO/ODBC and managed Npgsql both read a row from the selected PostgreSQL database. | Required architecture |

## Release scope

The first build covers local company creation and opening, master setup, one stock item class, and tax-free customer sales invoices with immediate posting. Keep purchasing and payments, tax calculation, credits, order fulfillment, edit or reversal of posted documents, serial/lot tracking, and business integrations outside this slice. The app, design, code, schema, fixtures, UI artwork, and tests are original.

## Required architecture

Use a multi-project **Windows x86 desktop** solution with **.NET Framework 4.8**, **native C++/Win32/MFC**, **C# WinForms**, **C++/CLI**, **COM**, and **PostgreSQL**. Compile the native and managed binaries with **MSBuild**. The application runs in one desktop process and uses one company database per active session. The x86 requirement applies to the desktop process and its client components. PostgreSQL runs as a separate database service.

| Technology | Required use in the MVP |
| --- | --- |
| **Windows, MSVC, Win32 and MFC** | Implement the desktop shell, native command routing, resource-backed company wizard, item editor and invoice editor. Compile the native posting engine as a separate DLL with a native debugger call path. |
| **C# and .NET Framework 4.8** | Implement the x86 launcher, managed provisioning, business models and managed data access. Use **WinForms** for customer and vendor maintenance and the invoice list. |
| **C++/CLI** | Use a mixed-mode DLL for managed startup into the native shell, native launch of WinForms, and managed invoice list drill-down back to the native invoice editor. Marshal typed requests, stable keys, session tokens, and errors across the boundary. |
| **COM, ADO and ODBC** | Use COM-based ADO for the native persistence adapter through a 32-bit PostgreSQL ODBC driver. Also expose a small COM-visible company selector or session-status service and exercise it from a real native command. Register its class factory for the application lifetime using original interface identifiers. Verify activation, reference cleanup and revocation on exit. Keep WinForms navigation in C++/CLI. |
| **PostgreSQL and Npgsql** | PostgreSQL 18 is the training database baseline. Use a catalog and separate company databases. C# provisioning, managed master writes, and invoice-list queries use Npgsql. Native item, invoice and posting code use ADO/ODBC against the same company schema. Pin compatible driver and library versions for the chosen x86 and .NET Framework combination. |
| **Visual Studio and MSBuild** | Build the complete solution from the command line and from Visual Studio. Provide Debug/x86 and Release/x86 configurations. Map native projects to Win32 and managed projects to x86. Use the MSVC v142 toolset. Document the MFC and C++/CLI components, Windows SDK, .NET Framework targeting pack, and dependency restore. Generate native and managed debug symbols and verify mixed-mode debugging. |

Prove the stack on a clean Windows environment before feature work. Launch through C# and C++/CLI into MFC, open one WinForms view from the native shell, exercise COM activation from native code, and read the same test row through ADO/ODBC and Npgsql. Retain the documented build command and debugger checkpoints as the first work package’s exit evidence.

```mermaid
flowchart TD
    Host["C# and .NET Framework 4.8 launcher"] --> Bridge["C++/CLI bridge"]
    Host --> COM["COM class factory and company service"]
    Bridge --> Shell["Win32 and MFC shell"]
    Shell --> COM
    Shell --> Company["MFC company wizard and session"]
    Company -->|"Provision company"| Bridge
    Bridge --> Provision["C# company provisioner"]
    Shell -->|"Launch managed view"| Bridge
    Bridge --> Masters["WinForms customer and vendor maintenance"]
    Bridge --> List["WinForms invoice list"]
    Masters --> ManagedData["C# business and data access"]
    List --> ManagedData
    List -->|"Open by invoice key and session token"| Bridge
    Bridge -->|"Open persisted invoice"| Tasks["MFC item and invoice dialogs"]
    Shell --> Tasks
    Tasks --> Posting["Native C++ posting DLL"]
    Tasks --> Records["Native keyed-record adapter"]
    Posting --> Records
    Records --> NativeDriver["COM ADO and x86 ODBC"]
    ManagedData --> ManagedDriver["Npgsql"]
    Provision --> ManagedDriver
    NativeDriver --> Database[("PostgreSQL catalog and company databases")]
    ManagedDriver --> Database
```

| Project or boundary | Owns | Architectural acceptance |
| --- | --- | --- |
| Managed launcher and C++/CLI bridge | Starts the x86 desktop host on an STA UI thread. Passes typed requests including company identity, record key and outcome. Translates errors and owns lifetime of objects that cross the boundary. | Document a debugger trace from managed startup through C++/CLI to the native shell, native to managed maintenance, and managed invoice list back to the native invoice form. |
| Company setup and session | MFC wizard controls navigation. The managed provisioner creates the database and seeds the schema and settings. Native session opening establishes company context for both stacks. Close releases access and invalidates that context. | Complete T01, T02, T08 and T09 and capture the ordered session transitions. |
| Managed maintenance and queries | WinForms customer and vendor views, controllers, business models and repositories. A separate list controller maps filters to a parameterized invoice query and invokes drill-down. | Maintain and reopen both master record types. Open a native invoice from the managed list using a stored key, including when a reference is shared. |
| Native task modules | Win32/MFC dialogs, resource controls, lookups, command routing, edit buffers and user validation for item and invoice. The native vendor lookup reads rows created by managed maintenance. | Trace an item save through the keyed adapter. Trace an invoice save through the native posting library. Validate that the native task reloads data on drill-down. |
| Native record adapter | Provides find-by-key, ordered search, read, insert, update, and transaction methods. Maps a small set of typed records, keys and results to PostgreSQL via ADO/ODBC. | Native item and invoice operations use the adapter against PostgreSQL, with observable start, commit, rollback and conflict paths. |
| Native posting DLL | Owns the entire posting transaction, receives a validated invoice draft and returns the persisted key or a recoverable error. | Capture one valid post, rollback after a staged write, a double-submit or retry, and a two-client conflict. Stock, journal and invoice reconciliation must match the specification. |

## Data and boundary contracts

- **Company context.** Use an application-owned catalog of stable company IDs, display codes, database names, and provisioning status. Give every opened session a distinct token. Both stacks resolve database access from that same context and verify that the connected database belongs to the selected company. Drill-down validates the session token before loading a record. Bind company database names to generated identifiers.
- **Company access.** Hold a shared company access lease for each ready session. Keep the lease lifetime separate from per-operation connections. Closing or recovering from a failed open releases the lease and all resources acquired by that attempt.
- **Provisioning.** Database creation and in-database migrations are separate operations. Reserve the normalized company code before provisioning and publish it only after the schema and starter chart are ready. On failure, track and reconcile only the resources created by that operation. Retry the same code without reusing another company’s database.
- **Data model.** Within a company database use stable keys for customer, vendor, item, invoice header and invoice lines, inventory balance and movement, account and journal lines. Use business-code uniqueness, foreign keys, and distinct invoice identity and save-operation identity. Use schema migrations shared by both access paths. Preserve invoice snapshots independently of current master record values.
- **Posting transaction.** Read current eligibility and stock using the same native connection that performs the writes. Serialize competing updates to affected item balances in a deterministic order. Persist the invoice, stock, journal and operation result together. An uncertain save outcome can be resolved by checking the operation ID. A reused ID with a different request returns a conflict.
- **List to form.** The managed SQL query returns display data and the hidden immutable invoice key. Use parameterized filters and explicit stable ordering. Send the company session token and invoice key to the native task; load the full document through the native adapter to verify that both stacks share consistent data and identity.
- **Debug and test data.** Provide a repeatable local setup that works from an empty catalog, a fixture reset restricted to application-owned training databases, deterministic acceptance data, and a controlled failure hook available to the test build.

## Development workflow input

**Title** · Build the Workshop Accounting desktop onboarding MVP

**User story** · As a developer new to a mixed native and managed desktop accounting codebase, I want to create a company, maintain three master record types, post a customer invoice, and reopen it from a managed list so I can follow a feature across the same kinds of components.

**Requirements and criteria** · Use the 20 functional requirements, the technology table and T01 through T10 as the acceptance baseline. Work in a new repository using this document, fictional fixtures, and dependencies with publicly accessible documentation. Record the new repository and base revision when the implementation brief is approved.

| Order | Work package for build agents | Evidence to carry forward |
| --- | --- | --- |
| 1 | Prove the Windows x86 toolchain, run the managed launcher and MFC shell, and exercise the C++/CLI bridge, COM service and both independent PostgreSQL paths. | MSBuild Debug/x86 and Release/x86 build commands, mixed-mode symbols and the initial T10 trace. |
| 2 | Build the company wizard, provisioning, session lifecycle, schema and seed chart. | T01, T02 and close/switch evidence from T09. |
| 3 | Build managed customer/vendor forms and models, native item dialog and record adapter, primary vendor lookup and opening stock. | T03, opening journal from T04, and native lookup of the vendor saved by managed code. |
| 4 | Build native invoice editor and posting DLL. Validate date, duplicate references and whole-unit stock. Add accounting view and recovery tests. | T04, T05, T06 and the journal/stock reconciliation. |
| 5 | Build the managed invoice list, filters, and native drill-down. Exercise sessions and historical documents. | T07, T08, duplicate-reference drill-down from T05, and the cross-boundary debugger trace. |
| 6 | Package the new solution, local setup/reset, an architecture and debugger guide, and tests for a trainee. Have an independent reviewer inspect the exact candidate and verify the source of code, schemas, assets, and fixtures. | Build and runtime evidence for the exact candidate, requirements traceability, original inputs and dependencies, and the handoff record. |

Submit this specification as the input to a development workflow. Use the work packages to produce an implementation brief for the new repository. Use the same specification version and record the exact candidate revision during validation, review and handoff. Evaluate architecture through the actual desktop entry points and debugger traces.

The implementation handoff includes setup instructions, a dependency list, test commands, and a short debugger guide. Document the source of the resulting code, schema, assets, and fixtures.
