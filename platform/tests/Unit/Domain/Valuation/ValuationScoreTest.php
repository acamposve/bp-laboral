<?php

namespace Tests\Unit\Domain\Valuation;

use App\Domain\Valuation\ValuationScore;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;
use Tests\Support\Factories\ValuationScoreFactory;

/**
 * Pure unit test: no Laravel application, database, or HTTP kernel is booted.
 */
final class ValuationScoreTest extends TestCase
{
    public function test_it_sums_the_shared_factor_fixture(): void
    {
        $score = ValuationScoreFactory::make();

        self::assertSame(595, $score->points);
        self::assertTrue($score->isAtLeast(595));
        self::assertFalse($score->isAtLeast(596));
    }

    public function test_overrides_replace_individual_factors(): void
    {
        $score = ValuationScoreFactory::make([
            'educacion' => 125,
            'riesgo' => 0,
        ]);

        self::assertSame(563, $score->points);
    }

    public function test_it_rejects_negative_factor_points(): void
    {
        $this->expectException(InvalidArgumentException::class);
        $this->expectExceptionMessage('cannot be negative');

        ValuationScore::fromFactors(['educacion' => -1]);
    }
}
