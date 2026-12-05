<?php

/*
|--------------------------------------------------------------------------
| ADR 0001 layer boundaries
|--------------------------------------------------------------------------
|
| Target layout: App\Domain, App\Application, App\Infrastructure, App\Http.
| The current Laravel skeleton has App\Domain (added with B0-33), App\Http,
| App\Models, and App\Providers; App\Application and App\Infrastructure do not
| exist yet. The assertions for those two namespaces are forward-looking: they
| become effective when the first class lands, without being skipped silently.
|
| App\Models\User is the Laravel auth skeleton, not the ADR Infrastructure
| location. It is deliberately absent from the outer-layer allowlists; if an
| Application/Http class starts using it, this test flags the discrepancy.
| Application is allowed to use Infrastructure because ADR 0001 says Eloquent
| models are used directly by Application (and Http).
|
*/

/**
 * Strip comments, inline HTML, and string literals so the boundary check looks
 * at executable tokens only.
 *
 * Limitations: dynamic dispatch (`call_user_func('request')`, variable
 * functions), runtime class aliases, and code evaluated from strings are not
 * visible to this static scan. The arch() dependency checks cover normal
 * imports and class usage; keep this scan as a belt-and-braces check.
 */
function domainSourceCode(string $contents): string
{
    $code = '';

    foreach (token_get_all($contents) as $token) {
        if (is_array($token)) {
            if (in_array($token[0], [T_COMMENT, T_DOC_COMMENT, T_INLINE_HTML, T_CONSTANT_ENCAPSED_STRING, T_ENCAPSED_AND_WHITESPACE], true)) {
                continue;
            }

            $code .= $token[1];
        } else {
            $code .= $token;
        }
    }

    return $code;
}

arch('domain layer uses only domain code')
    ->expect('App\Domain')
    ->toOnlyUse('App\Domain');

arch('application may depend on domain and infrastructure, but not http')
    ->expect('App\Application')
    ->toOnlyUse(['App\Application', 'App\Domain', 'App\Infrastructure', 'Illuminate']);

arch('infrastructure may depend on domain and application, but not http')
    ->expect('App\Infrastructure')
    ->toOnlyUse(['App\Infrastructure', 'App\Domain', 'App\Application', 'Illuminate']);

arch('http may depend on domain, application, and infrastructure')
    ->expect('App\Http')
    ->toOnlyUse(['App\Http', 'App\Domain', 'App\Application', 'App\Infrastructure', 'Illuminate']);

test('domain source contains no Laravel, Eloquent, request(), or DB:: references', function (): void {
    $directory = dirname(__DIR__, 2).'/app/Domain';
    $files = new RecursiveIteratorIterator(
        new RecursiveDirectoryIterator($directory, FilesystemIterator::SKIP_DOTS)
    );

    foreach ($files as $file) {
        if (! $file instanceof SplFileInfo || $file->getExtension() !== 'php') {
            continue;
        }

        $contents = file_get_contents($file->getPathname());

        if ($contents === false) {
            throw new RuntimeException('Unable to read domain file: '.$file->getPathname());
        }

        $code = domainSourceCode($contents);

        expect($code)
            ->not->toMatch('/Illuminate/i')
            ->not->toMatch('/Eloquent/i')
            ->not->toMatch('/\brequest\s*\(/i')
            ->not->toMatch('/\bDB\s*::/i');
    }
});

test('domain scanner ignores comments/strings but catches leading-slash and spaced variants', function (): void {
    $commentsAndStrings = <<<'PHP'
    <?php
    // Illuminate Eloquent request( DB::
    $note = 'Illuminate Eloquent request( DB::';
    PHP;

    $clean = domainSourceCode($commentsAndStrings);

    expect($clean)
        ->not->toMatch('/Illuminate/i')
        ->not->toMatch('/Eloquent/i')
        ->not->toMatch('/\brequest\s*\(/i')
        ->not->toMatch('/\bDB\s*::/i');

    $bypasses = <<<'PHP'
    <?php
    \request();
    DB :: table('users');
    \Illuminate\Support\Str::random();
    PHP;

    $code = domainSourceCode($bypasses);

    expect($code)->toMatch('/\brequest\s*\(/i');
    expect($code)->toMatch('/\bDB\s*::/i');
    expect($code)->toMatch('/Illuminate/i');
});
