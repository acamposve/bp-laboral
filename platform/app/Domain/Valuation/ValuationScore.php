<?php

namespace App\Domain\Valuation;

use InvalidArgumentException;

/**
 * Pure valuation score.
 *
 * The legacy administrative and workshop forms both compute the total as an
 * unweighted sum of their factor inputs. This value object keeps that rule
 * isolated from HTTP, Eloquent, and the database.
 */
final readonly class ValuationScore
{
    private function __construct(public int $points) {}

    /**
     * @param  array<array-key, mixed>  $factors
     */
    public static function fromFactors(array $factors): self
    {
        if ($factors === []) {
            throw new InvalidArgumentException('At least one valuation factor is required.');
        }

        $points = 0;

        foreach ($factors as $factor => $value) {
            if (! is_string($factor) || $factor === '') {
                throw new InvalidArgumentException('Valuation factor names must be non-empty strings.');
            }

            if (! is_int($value)) {
                throw new InvalidArgumentException(sprintf('Valuation factor "%s" must be an integer.', $factor));
            }

            if ($value < 0) {
                throw new InvalidArgumentException(sprintf('Valuation factor "%s" cannot be negative.', $factor));
            }

            $points += $value;
        }

        return new self($points);
    }

    public function isAtLeast(int $minimum): bool
    {
        return $this->points >= $minimum;
    }
}
