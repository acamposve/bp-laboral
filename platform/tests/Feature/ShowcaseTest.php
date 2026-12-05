<?php

namespace Tests\Feature;

use Tests\TestCase;

/**
 * Class-based so PHPStan level 8 can type `$this`.
 */
class ShowcaseTest extends TestCase
{
    public function test_showcase_route_renders_component_sections(): void
    {
        $response = $this->get('/showcase');

        $response->assertOk();
        $response->assertSee('Component showcase');
        $response->assertSee('Buttons &amp; actions', false);
        $response->assertSee('Form fields');
        $response->assertSee('Table &amp; states', false);
        $response->assertSee('role="dialog"', false);
    }
}
