<?php

namespace Tests\Feature;

use Tests\TestCase;

/**
 * Class-based (PHPUnit-compatible) so PHPStan level 8 can type `$this`.
 * Pest 4 runs these tests alongside closure-style ones.
 */
class HealthTest extends TestCase
{
    public function test_health_endpoint_responds(): void
    {
        $this->get('/up')->assertOk();
    }

    public function test_welcome_page_is_served(): void
    {
        $this->get('/')->assertOk();
    }
}
