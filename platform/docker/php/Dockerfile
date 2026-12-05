FROM php:8.4-cli

RUN apt-get update && apt-get install -y --no-install-recommends \
        git unzip libpq-dev $PHPIZE_DEPS \
    && docker-php-ext-install pdo_pgsql bcmath opcache pcntl \
    && apt-get clean && rm -rf /var/lib/apt/lists/*

RUN printf "memory_limit=512M\n" > /usr/local/etc/php/conf.d/zz-app.ini

COPY --from=composer:2 /usr/bin/composer /usr/bin/composer

WORKDIR /app

# The source is bind-mounted in docker-compose; this image only provides the runtime.
CMD ["php", "-v"]
