<!DOCTYPE html>
<html lang="{{ str_replace('_', '-', app()->getLocale()) }}">
<head>
    <meta charset="utf-8">
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Component showcase — {{ config('app.name', 'BPlaboral') }}</title>

    @if (file_exists(public_path('build/manifest.json')) || file_exists(public_path('hot')))
        @vite(['resources/css/app.css', 'resources/js/app.js'])
    @endif
</head>
<body class="min-h-screen bg-neutral-50 text-neutral-900">
    <a href="#main-content" class="sr-only focus:not-sr-only focus:absolute focus:left-4 focus:top-4 focus:z-50 focus:rounded-md focus:bg-white focus:px-4 focus:py-2 focus:text-blue-700 focus:underline focus:outline focus:outline-2 focus:outline-offset-2 focus:outline-blue-600">
        Skip to content
    </a>

    <header class="border-b border-neutral-200 bg-white">
        <div class="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-4 py-4 sm:px-6 lg:px-8">
            <a href="/" class="text-lg font-semibold tracking-tight text-neutral-900 focus:rounded-sm focus:outline focus:outline-2 focus:outline-offset-2 focus:outline-blue-600">
                BPlaboral
            </a>
            <span class="rounded-full bg-blue-50 px-3 py-1 text-xs font-semibold uppercase tracking-wide text-blue-700">
                B0-37 · Component showcase
            </span>
        </div>
    </header>

    <main id="main-content" class="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <div class="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
            <div class="max-w-2xl">
                <p class="text-sm font-semibold uppercase tracking-wide text-blue-700">Phase 0 · UI foundation</p>
                <h1 class="mt-2 text-3xl font-semibold tracking-tight text-neutral-950 sm:text-4xl">Component showcase</h1>
                <p class="mt-3 text-base leading-7 text-neutral-600">
                    Representative buttons, fields, tables, states, dialogs, and alerts using the current Tailwind/Vite
                    foundation. These are static primitives, not an approved business workflow or a replacement for B0-22.
                </p>
            </div>
            <a href="/" class="inline-flex w-fit items-center rounded-md border border-neutral-300 bg-white px-4 py-2 text-sm font-semibold text-neutral-800 shadow-sm hover:bg-neutral-100 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                Back to home
            </a>
        </div>

        <div class="mt-8 grid grid-cols-1 gap-6 lg:grid-cols-2">
            <section aria-labelledby="buttons-heading" class="rounded-xl border border-neutral-200 bg-white p-6 shadow-sm">
                <h2 id="buttons-heading" class="text-xl font-semibold text-neutral-950">Buttons &amp; actions</h2>
                <p class="mt-2 text-sm text-neutral-600">Primary, secondary, outline, destructive, disabled, and text actions.</p>
                <div class="mt-5 flex flex-wrap items-center gap-3">
                    <button type="button" class="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                        Primary action
                    </button>
                    <button type="button" class="rounded-md border border-neutral-300 bg-white px-4 py-2 text-sm font-semibold text-neutral-800 shadow-sm hover:bg-neutral-100 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                        Secondary
                    </button>
                    <button type="button" class="rounded-md border border-blue-600 bg-white px-4 py-2 text-sm font-semibold text-blue-700 hover:bg-blue-50 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                        Outline
                    </button>
                    <button type="button" class="rounded-md bg-rose-700 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-rose-800 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-rose-700">
                        Destructive
                    </button>
                    <button type="button" disabled class="cursor-not-allowed rounded-md bg-neutral-100 px-4 py-2 text-sm font-semibold text-neutral-600">
                        Disabled
                    </button>
                    <a href="#main-content" class="rounded-sm text-sm font-semibold text-blue-700 underline underline-offset-4 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                        Text link
                    </a>
                </div>
            </section>

            <section aria-labelledby="alerts-heading" class="rounded-xl border border-neutral-200 bg-white p-6 shadow-sm">
                <h2 id="alerts-heading" class="text-xl font-semibold text-neutral-950">Alerts</h2>
                <p class="mt-2 text-sm text-neutral-600">Status, warning, information, and error feedback.</p>
                <div class="mt-5 space-y-3">
                    <div role="status" class="rounded-md border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-900">
                        <span class="font-semibold">Saved.</span> The valuation draft was stored.
                    </div>
                    <div role="status" class="rounded-md border border-blue-200 bg-blue-50 px-4 py-3 text-sm text-blue-900">
                        <span class="font-semibold">Information.</span> Percentiles are recalculated nightly.
                    </div>
                    <div role="status" class="rounded-md border border-amber-300 bg-amber-50 px-4 py-3 text-sm text-amber-950">
                        <span class="font-semibold">Attention.</span> This row has no persisted factor breakdown.
                    </div>
                    <div role="alert" class="rounded-md border border-rose-300 bg-rose-50 px-4 py-3 text-sm text-rose-900">
                        <span class="font-semibold">Error.</span> The selected band is not configured for this company.
                    </div>
                </div>
            </section>

            <section aria-labelledby="fields-heading" class="rounded-xl border border-neutral-200 bg-white p-6 shadow-sm lg:col-span-2">
                <h2 id="fields-heading" class="text-xl font-semibold text-neutral-950">Form fields</h2>
                <p class="mt-2 text-sm text-neutral-600">Labels, help text, validation, and disabled states.</p>

                <form class="mt-5 grid grid-cols-1 gap-5 sm:grid-cols-2" onsubmit="return false">
                    <div>
                        <label for="job-title" class="block text-sm font-semibold text-neutral-800">Job title <span class="text-rose-700">*</span></label>
                        <input id="job-title" name="job_title" type="text" required value="Analista de nómina" class="mt-1 block w-full rounded-md border border-neutral-300 bg-white px-3 py-2 text-sm text-neutral-900 shadow-sm placeholder:text-neutral-500 focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-600" />
                        <p class="mt-1 text-xs text-neutral-600">Use the title shown in the job catalogue.</p>
                    </div>

                    <div>
                        <label for="job-email" class="block text-sm font-semibold text-neutral-800">Contact email</label>
                        <input id="job-email" name="job_email" type="email" autocomplete="email" placeholder="name@example.com" class="mt-1 block w-full rounded-md border border-neutral-300 bg-white px-3 py-2 text-sm text-neutral-900 shadow-sm placeholder:text-neutral-500 focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-600" />
                    </div>

                    <div>
                        <label for="job-category" class="block text-sm font-semibold text-neutral-800">Category</label>
                        <select id="job-category" name="job_category" class="mt-1 block w-full rounded-md border border-neutral-300 bg-white px-3 py-2 text-sm text-neutral-900 shadow-sm focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-600">
                            <option>Administrative</option>
                            <option>Workshop</option>
                        </select>
                    </div>

                    <div>
                        <label for="job-notes" class="block text-sm font-semibold text-neutral-800">Notes</label>
                        <textarea id="job-notes" name="job_notes" rows="3" class="mt-1 block w-full rounded-md border border-neutral-300 bg-white px-3 py-2 text-sm text-neutral-900 shadow-sm placeholder:text-neutral-500 focus:border-blue-600 focus:outline-none focus:ring-2 focus:ring-blue-600" placeholder="Optional context"></textarea>
                    </div>

                    <div class="sm:col-span-2">
                        <fieldset>
                            <legend class="text-sm font-semibold text-neutral-800">Valuation format</legend>
                            <div class="mt-2 flex flex-wrap gap-5">
                                <label class="flex items-center gap-2 text-sm text-neutral-700">
                                    <input type="radio" name="format" value="detailed" checked class="h-4 w-4 border-neutral-400 text-blue-600 focus:ring-2 focus:ring-blue-600" />
                                    Detailed factors
                                </label>
                                <label class="flex items-center gap-2 text-sm text-neutral-700">
                                    <input type="radio" name="format" value="direct" class="h-4 w-4 border-neutral-400 text-blue-600 focus:ring-2 focus:ring-blue-600" />
                                    Direct score
                                </label>
                            </div>
                        </fieldset>

                        <label class="mt-4 flex items-center gap-2 text-sm text-neutral-700">
                            <input type="checkbox" name="notify" class="h-4 w-4 rounded border-neutral-400 text-blue-600 focus:ring-2 focus:ring-blue-600" />
                            Notify the compensation team
                        </label>
                    </div>

                    <div class="sm:col-span-2">
                        <label for="job-code" class="block text-sm font-semibold text-neutral-800">Job code</label>
                        <input id="job-code" name="job_code" type="text" value="ADM-001" aria-invalid="true" aria-describedby="job-code-error" class="mt-1 block w-full rounded-md border border-rose-500 bg-white px-3 py-2 text-sm text-neutral-900 shadow-sm focus:border-rose-600 focus:outline-none focus:ring-2 focus:ring-rose-600" />
                        <p id="job-code-error" class="mt-1 text-sm font-medium text-rose-700">This code is already assigned.</p>
                    </div>

                    <div class="sm:col-span-2">
                        <label for="disabled-field" class="block text-sm font-semibold text-neutral-800">Disabled field</label>
                        <input id="disabled-field" name="disabled_field" type="text" value="Read only" disabled class="mt-1 block w-full rounded-md border border-neutral-300 bg-neutral-100 px-3 py-2 text-sm text-neutral-600" />
                    </div>
                </form>
            </section>

            <section aria-labelledby="table-heading" class="rounded-xl border border-neutral-200 bg-white p-6 shadow-sm lg:col-span-2">
                <div class="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
                    <div>
                        <h2 id="table-heading" class="text-xl font-semibold text-neutral-950">Table &amp; states</h2>
                        <p class="mt-2 text-sm text-neutral-600">A responsive data table with status badges, plus empty and loading states.</p>
                    </div>
                    <span class="w-fit rounded-full bg-neutral-100 px-3 py-1 text-xs font-semibold text-neutral-700">4 sample rows</span>
                </div>

                <p class="mt-3 text-xs text-neutral-600 sm:hidden">Scroll the table horizontally to see score and status.</p>

                <div class="mt-3 overflow-x-auto rounded-lg border border-neutral-200">
                    <table class="min-w-full divide-y divide-neutral-200 text-left text-sm">
                        <caption class="sr-only">Example valuation rows</caption>
                        <thead class="bg-neutral-50">
                            <tr>
                                <th scope="col" class="px-4 py-3 font-semibold text-neutral-700">Job</th>
                                <th scope="col" class="px-4 py-3 font-semibold text-neutral-700">Category</th>
                                <th scope="col" class="px-4 py-3 font-semibold text-neutral-700">Score</th>
                                <th scope="col" class="px-4 py-3 font-semibold text-neutral-700">Status</th>
                            </tr>
                        </thead>
                        <tbody class="divide-y divide-neutral-200 bg-white">
                            <tr>
                                <td class="whitespace-nowrap px-4 py-3 font-medium text-neutral-900">Analista de nómina</td>
                                <td class="px-4 py-3 text-neutral-600">Administrative</td>
                                <td class="px-4 py-3 text-neutral-600">595</td>
                                <td class="px-4 py-3"><span class="inline-flex rounded-full bg-emerald-100 px-2.5 py-1 text-xs font-semibold text-emerald-800">Complete</span></td>
                            </tr>
                            <tr>
                                <td class="whitespace-nowrap px-4 py-3 font-medium text-neutral-900">Operario de planta</td>
                                <td class="px-4 py-3 text-neutral-600">Workshop</td>
                                <td class="px-4 py-3 text-neutral-600">380</td>
                                <td class="px-4 py-3"><span class="inline-flex rounded-full bg-amber-100 px-2.5 py-1 text-xs font-semibold text-amber-900">Pending</span></td>
                            </tr>
                            <tr>
                                <td class="whitespace-nowrap px-4 py-3 font-medium text-neutral-900">Jefe de sector</td>
                                <td class="px-4 py-3 text-neutral-600">Administrative</td>
                                <td class="px-4 py-3 text-neutral-600">616</td>
                                <td class="px-4 py-3"><span class="inline-flex rounded-full bg-blue-100 px-2.5 py-1 text-xs font-semibold text-blue-800">Draft</span></td>
                            </tr>
                            <tr>
                                <td class="whitespace-nowrap px-4 py-3 font-medium text-neutral-900">Auxiliar de personal</td>
                                <td class="px-4 py-3 text-neutral-600">Administrative</td>
                                <td class="px-4 py-3 text-neutral-600">257</td>
                                <td class="px-4 py-3"><span class="inline-flex rounded-full bg-rose-100 px-2.5 py-1 text-xs font-semibold text-rose-800">Needs review</span></td>
                            </tr>
                        </tbody>
                    </table>
                </div>

                <div class="mt-5 grid grid-cols-1 gap-4 md:grid-cols-2">
                    <div class="rounded-lg border border-dashed border-neutral-300 bg-neutral-50 p-5">
                        <h3 class="text-sm font-semibold text-neutral-900">Empty state</h3>
                        <p class="mt-1 text-sm text-neutral-600">No rows match the current filters.</p>
                        <button type="button" class="mt-3 rounded-md border border-neutral-300 bg-white px-3 py-2 text-sm font-semibold text-neutral-800 hover:bg-neutral-100 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                            Clear filters
                        </button>
                    </div>

                    <div class="rounded-lg border border-neutral-200 bg-white p-5" aria-busy="true">
                        <h3 class="text-sm font-semibold text-neutral-900">Loading state</h3>
                        <p class="mt-1 text-sm text-neutral-600">Rows are being calculated.</p>
                        <div class="mt-4 space-y-2" aria-hidden="true">
                            <div class="h-3 w-4/5 rounded bg-neutral-200"></div>
                            <div class="h-3 w-3/5 rounded bg-neutral-200"></div>
                            <div class="h-3 w-2/3 rounded bg-neutral-200"></div>
                        </div>
                        <p class="sr-only" role="status">Loading example rows</p>
                    </div>
                </div>
            </section>

            <section aria-labelledby="dialog-heading" class="rounded-xl border border-neutral-200 bg-white p-6 shadow-sm lg:col-span-2">
                <h2 id="dialog-heading" class="text-xl font-semibold text-neutral-950">Dialog</h2>
                <p class="mt-2 text-sm text-neutral-600">Static dialog primitive; focus management and open/close behavior are page-level work.</p>

                <div role="dialog" aria-labelledby="dialog-title" aria-describedby="dialog-description" class="mt-5 max-w-lg rounded-xl border border-neutral-200 bg-white p-6 shadow-lg">
                    <h3 id="dialog-title" class="text-lg font-semibold text-neutral-950">Confirm status change</h3>
                    <p id="dialog-description" class="mt-2 text-sm leading-6 text-neutral-600">
                        This action will mark the selected valuation as reviewed. The underlying data and permissions
                        must be supplied by the feature that uses this dialog.
                    </p>
                    <div class="mt-5 flex flex-wrap justify-end gap-3">
                        <button type="button" class="rounded-md border border-neutral-300 bg-white px-4 py-2 text-sm font-semibold text-neutral-800 hover:bg-neutral-100 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                            Cancel
                        </button>
                        <button type="button" class="rounded-md bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600">
                            Confirm
                        </button>
                    </div>
                </div>
            </section>
        </div>
    </main>
</body>
</html>
