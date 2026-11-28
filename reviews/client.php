<?php
require_once __DIR__ . '/../includes/member4_ui.php';

$reviews = [
    ['Alex Morgan', 5, 'Thoughtful analysis and a clear handover. I would gladly work together again.', 'Sales Forecasting Dashboard'],
    ['Taylor Lee', 4, 'Delivered a strong first version and responded quickly to feedback.', 'Product Image Classification'],
];

ob_start();
?>
<section class="review-grid" aria-label="Reviews received by client">
    <?php foreach ($reviews as [$reviewer, $rating, $comment, $project]): ?>
        <article class="review-card">
            <div class="review-card-top">
                <div>
                    <h2><?= member4_escape($reviewer) ?></h2>
                    <p class="review-project"><?= member4_escape($project) ?></p>
                </div>
                <span class="rating-number"><?= (int)$rating ?>.0 <span aria-hidden="true">★</span></span>
            </div>
            <div class="stars" role="img" aria-label="<?= (int)$rating ?> out of 5 stars">
                <?php for ($star = 1; $star <= 5; $star++): ?><span class="<?= $star <= $rating ? 'filled' : '' ?>" aria-hidden="true">★</span><?php endfor; ?>
            </div>
            <p class="review-comment"><?= member4_escape($comment) ?></p>
        </article>
    <?php endforeach; ?>
</section>
<?php
$content = ob_get_clean();
member4_render_page('Client', 'Reviews', 'Ratings & Reviews', 'Feedback from completed project collaborations', $content);
