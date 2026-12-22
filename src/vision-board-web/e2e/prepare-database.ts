import { execSync } from 'node:child_process';

/** Recreates the disposable VisionBoard_E2E database from the real migrations. */
export default function prepareDatabase(): void {
  if (!process.env['ConnectionStrings__Default']?.includes('Database=VisionBoard_E2E;')) {
    throw new Error('Refusing to reset a database other than VisionBoard_E2E.');
  }
  const ef = (command: string) =>
    execSync(`dotnet ef database ${command} --configuration Release --no-build --project ../VisionBoard.Api`, {
      // Errors only: seeding the templates logs hundreds of lines.
      stdio: ['ignore', 'ignore', 'inherit'],
    });
  ef('drop --force');
  ef('update');
}
