<?php
require_once __DIR__ . '/../includes/member4_ui.php';

$payments = [
    ['Sales Forecasting Dashboard', '$1,150.00', 'Nov 18, 2026', 'Paid'],
    ['Product Image Classification', '$650.00', 'Nov 20, 2026', 'Pending'],
];

ob_start();
?>
<section class="panel table-panel" aria-label="Freelancer payment history">
    <div class="table-scroll">
        <table>
            <thead><tr><th scope="col">Project</th><th scope="col">Amount</th><th scope="col">Date</th><th scope="col">Status</th></tr></thead>
            <tbody>
            <?php foreach ($payments as [$project, $amount, $date, $status]): ?>
                <tr>
                    <td data-label="Project" class="project-cell"><?= member4_escape($project) ?></td>
                    <td data-label="Amount" class="amount-cell"><?= member4_escape($amount) ?></td>
                    <td data-label="Date"><?= member4_escape($date) ?></td>
                    <td data-label="Status"><span class="status status-<?= strtolower(member4_escape($status)) ?>"><?= member4_escape($status) ?></span></td>
                </tr>
            <?php endforeach; ?>
            </tbody>
        </table>
    </div>
</section>
<?php
$content = ob_get_clean();
member4_render_page('Freelancer', 'Payments', 'Payments', 'View recorded project payments and transaction statuses', $content);
