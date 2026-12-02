# TODO

- Update this completion notes file with changes

# Completed tasks

- Added "Review - " comments for feedback to the Junior developer who built this
- Added "Notes - " comments for explainations around my design decisions or improvements for a later version
- Added `compose.yaml` for starting both frontend & backend docker containers
- Updated Readme

## Backend

- Fixed Delete URL behaviour (notes inline to change)
- Added `generateAlias()` functionality using .NET framework
- Created unit & integration tests for RandomAliasGenerator
- Added Pagination, used 5 per page for testing purposes
- Created missing DB seed data
- Added logging to `UrlsController`
- `dotnet test` runs successfully after fixing unit and integration tests

## Frontend

- Built UrlForm component reusing the css in index.css
- Added a confirmation window before deleting a row for better UX (had to update the original tests to support this)
- Created `useShortenUrlFormValidation` hook to separate form validation from the `ShortenForm` component, along with tests
- Moved Pagination logic into it's own hook to tidy up `useUrlShortener` and so that it can be reused
- `npm run test` runs successfully after fixing Vi tests

# AI Usage

I've used AI assistance in some areas to improve the speed of delivery. It's been used for research and assistenace but it hasn't been used to generate code.

- Assitance with writing unit tests for `RandomAliasGeneratorTest`
- Best way to implement `generateAlias()` using .NET framework
- Creating a plan for pagination
