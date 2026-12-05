<?php

namespace Tests\Support\Factories;

use App\Domain\Valuation\ValuationScore;

/**
 * Shared factory for pure valuation-score tests.
 *
 * Unlike a Laravel model factory, this is a plain static builder for a domain
 * value object: it does not extend Eloquent's Factory, use Faker, expose
 * make/create/states, or persist anything. The default values are the verified
 * V-ADM-01 administrative factor row from the 2024 snapshot (puntaje 595). No
 * database columns are invented here.
 */
final class ValuationScoreFactory
{
    /**
     * @var array<string, int>
     */
    public const DEFAULT_FACTORS = [
        'educacion' => 107,
        'experiencia' => 50,
        'problemas' => 75,
        'supervision' => 50,
        'financiera' => 30,
        'maquinarias' => 33,
        'contactos' => 0,
        'decisiones' => 40,
        'informacion' => 70,
        'esfuerzo' => 20,
        'mental' => 30,
        'sensorial' => 30,
        'ambiental' => 10,
        'riesgo' => 50,
    ];

    /**
     * @param  array<string, int>  $overrides
     */
    public static function make(array $overrides = []): ValuationScore
    {
        return ValuationScore::fromFactors(array_merge(self::DEFAULT_FACTORS, $overrides));
    }
}
