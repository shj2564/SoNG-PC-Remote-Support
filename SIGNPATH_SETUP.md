# SignPath setup after Foundation approval

The repository can publish unsigned releases before SignPath is configured. After the SignPath Foundation application is accepted:

1. Install/authorize the official SignPath GitHub App for this repository.
2. In SignPath, use the predefined GitHub.com Trusted Build System and link this repository/project.
3. Configure an artifact configuration that permits only `SoNGPC.exe` and enforces:
   - ProductName: `SoNG PC Remote Support`
   - FileVersion/ProductVersion: release version
   - Windows Authenticode signing.
4. Create a production signing policy that requires manual approval.
5. Add the following GitHub Actions repository configuration:
   - secret: `SIGNPATH_API_TOKEN`
   - variable: `SIGNPATH_ORGANIZATION_ID`
   - variable: `SIGNPATH_PROJECT_SLUG`
   - variable: `SIGNPATH_SIGNING_POLICY_SLUG`
6. Push the next version tag.
7. Manually approve the production signing request in SignPath.
8. Confirm the GitHub release contains a valid Authenticode-signed `SoNGPC.exe`.

The workflow uploads the unsigned artifact to GitHub before it submits the GitHub artifact ID to the official SignPath action.

Do not place API tokens, certificates, private keys, or production broker secrets in the repository.
