<?php

use Tests\TestCase;

/*
|--------------------------------------------------------------------------
| Pest configuration
|--------------------------------------------------------------------------
|
| Feature tests use the Laravel test case. Pure unit tests and architecture
| tests intentionally do not boot the application, so they stay isolated from
| the database and HTTP kernel.
|
| The current feature tests are HTTP-only, so RefreshDatabase is not configured
| or used yet. Add it here when the first database-backed feature test lands.
|
*/

uses(TestCase::class)->in('Feature');
