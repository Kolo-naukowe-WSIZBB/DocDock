# Contracts

## Frontend

## Database

### FileOperations

Manages file metadata in an existing, migrated SQLite database; it does not
read or modify the document files. Construct `FileOperations` with
`databasePath` (`string`), the path to the database.

`NewFileMetadata` contains `FileName` (`string`), `Extension` (`string`),
`Year` (`int`), `Month` (`int`), `FileType` (`string`), and `FileTagsJson`
(`string?`, valid JSON or `null`). `FileMetadata` contains the same fields plus
the database-generated `Id` (`long`).

```csharp
var file = new NewFileMetadata("report", "pdf", 2026, 12, "document", null);
var saved = await operations.AddFileAsync(file);
```

Each method also accepts an optional `cancellationToken` (`CancellationToken`)
to cancel the operation.

#### AddFileAsync

Creates a metadata record.

- Argument: `file` (`NewFileMetadata`), which has no ID:
  - `FileName` (`string`): File name without its extension.
  - `Extension` (`string`): File extension without a dot.
  - `Year` (`int`): Year associated with the file, from 1971 to 9999.
  - `Month` (`int`): Month associated with the file, from 1 to 12.
  - `FileType` (`string`): File category, such as `document` or `image`.
  - `FileTagsJson` (`string?`): Valid JSON containing tags, or `null`.
- Result: `Task<FileMetadata>` containing the record with its generated ID.

#### ReadFileAsync

Reads a metadata record.

- Argument: `id` (`long`), the record's ID.
- Result: `Task<FileMetadata?>` containing the record, or `null` if not found.

#### ListFileAsync

Lists file metadata records.

- Arguments: No arguments apart from the optional cancellation token.
- Result: `Task<IReadOnlyList<FileMetadata>>` containing all records, or an empty list.

#### UpdateFileAsync

Replaces the metadata for a record.

- Argument: `file` (`FileMetadata`), containing:
  - `Id` (`long`): ID of the record to update.
  - `FileName` (`string`): File name without its extension.
  - `Extension` (`string`): File extension without a dot.
  - `Year` (`int`): Year associated with the file, from 1971 to 9999.
  - `Month` (`int`): Month associated with the file, from 1 to 12.
  - `FileType` (`string`): File category, such as `document` or `image`.
  - `FileTagsJson` (`string?`): Valid JSON containing tags, or `null`.
- Result: `Task<bool>`; `true` if updated, `false` if not found.

#### DeleteFileAsync

Deletes a metadata record.

- Argument: `id` (`long`), the record's ID.
- Result: `Task<bool>`; `true` if deleted, `false` if not found.

## App
