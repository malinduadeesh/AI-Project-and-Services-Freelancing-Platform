(() => {
  'use strict';

  const STORAGE_KEY = 'ai_project_services_client_projects_demo_v1';
  const statuses = ['Open', 'In Progress', 'Completed', 'Cancelled'];
  const $ = (id) => document.getElementById(id);
  let projects = loadProjects();
  let toastTimer;

  function dateOffset(days) {
    const date = new Date();
    date.setDate(date.getDate() + days);
    return date.toISOString().slice(0, 10);
  }

  function loadProjects() {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved) return JSON.parse(saved);
    } catch (error) {
      console.warn('Could not read saved demo projects:', error);
    }
    // Sample record based on the Client Project module's demonstrated SQL data.
    return [{
      id: 1,
      title: 'AI Website Development - Updated',
      description: 'Develop an advanced AI-powered website with modern features.',
      budget: 75000,
      deadline: dateOffset(45),
      status: 'In Progress',
      postedDate: dateOffset(-1)
    }];
  }

  function persist() {
    try { localStorage.setItem(STORAGE_KEY, JSON.stringify(projects)); }
    catch (error) { showToast('Could not save changes in this browser.'); }
  }

  function escapeHTML(value) {
    return String(value ?? '').replace(/[&<>"']/g, (char) => ({
      '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;'
    })[char]);
  }

  function formatMoney(value) {
    return new Intl.NumberFormat('en-LK', { style: 'currency', currency: 'LKR', maximumFractionDigits: 2 }).format(Number(value) || 0);
  }

  function formatDate(value) {
    if (!value) return 'Not set';
    const date = new Date(`${value}T00:00:00`);
    return Number.isNaN(date.getTime()) ? 'Not set' : date.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' });
  }

  function statusClass(status) {
    return ({ 'Open': 'status-open', 'In Progress': 'status-progress', 'Completed': 'status-completed', 'Cancelled': 'status-cancelled' })[status] || 'status-open';
  }

  function statusMarkup(status) {
    return `<span class="status-badge ${statusClass(status)}">${escapeHTML(status)}</span>`;
  }

  function showToast(message) {
    const toast = $('toast');
    toast.textContent = message;
    toast.classList.add('show');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.classList.remove('show'), 2600);
  }

  function switchView(name) {
    const viewNames = ['dashboard', 'projects', 'create', 'details'];
    viewNames.forEach((view) => {
      $(`${view}View`).classList.toggle('active', view === name);
    });
    document.querySelectorAll('.nav-item').forEach((button) => button.classList.toggle('active', button.dataset.view === name));
    $('breadcrumbCurrent').textContent = ({ dashboard: 'Dashboard', projects: 'My Projects', create: $('projectId').value ? 'Edit Project' : 'Post a Project', details: 'Project Details' })[name];
    $('sidebar').classList.remove('open');
    if (name === 'dashboard') renderDashboard();
    if (name === 'projects') renderProjects();
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  function projectRow(project) {
    return `<article class="project-row">
      <div class="project-main"><div class="project-title">${escapeHTML(project.title)}</div><div class="project-desc">${escapeHTML(project.description)}</div></div>
      <div class="row-budget"><div class="row-label">BUDGET</div><div class="row-value">${formatMoney(project.budget)}</div></div>
      <div class="row-date"><div class="row-label">DEADLINE</div><div class="row-value">${formatDate(project.deadline)}</div></div>
      <div class="row-status">${statusMarkup(project.status)}</div>
      <div class="row-actions"><button class="icon-button" data-action="details" data-id="${project.id}" title="View project" aria-label="View ${escapeHTML(project.title)}">↗</button><button class="icon-button" data-action="edit" data-id="${project.id}" title="Edit project" aria-label="Edit ${escapeHTML(project.title)}">✎</button></div>
    </article>`;
  }

  function emptyState() {
    return `<div class="empty-state"><div class="empty-icon">＋</div><h3>No projects found</h3><p>Post your first project to start connecting with AI freelancers.</p><button class="button button-primary" data-action="create">Post a Project <span>→</span></button></div>`;
  }

  function renderDashboard() {
    $('statTotal').textContent = projects.length;
    $('statOpen').textContent = projects.filter((p) => p.status === 'Open').length;
    $('statProgress').textContent = projects.filter((p) => p.status === 'In Progress').length;
    $('statCompleted').textContent = projects.filter((p) => p.status === 'Completed').length;
    $('navProjectCount').textContent = projects.length;
    const recent = [...projects].sort((a, b) => String(b.postedDate).localeCompare(String(a.postedDate))).slice(0, 4);
    $('recentProjects').innerHTML = recent.length ? recent.map(projectRow).join('') : emptyState();
  }

  function renderProjects() {
    $('navProjectCount').textContent = projects.length;
    const query = $('projectSearch').value.trim().toLowerCase();
    const status = $('statusFilter').value;
    const filtered = [...projects].filter((project) => {
      const matchesQuery = project.title.toLowerCase().includes(query) || project.description.toLowerCase().includes(query);
      return matchesQuery && (status === 'All' || project.status === status);
    }).sort((a, b) => String(b.postedDate).localeCompare(String(a.postedDate)));
    $('allProjects').innerHTML = filtered.length ? filtered.map(projectRow).join('') : emptyState();
  }

  function resetForm() {
    $('projectForm').reset();
    $('projectId').value = '';
    $('projectDeadline').min = dateOffset(0);
    $('formError').textContent = '';
    $('formPageTitle').textContent = 'Post a Project';
    $('saveProjectButton').innerHTML = 'Publish Project <span>→</span>';
  }

  function openCreate() {
    resetForm();
    switchView('create');
  }

  function openEdit(id) {
    const project = projects.find((item) => item.id === Number(id));
    if (!project) return;
    resetForm();
    $('projectId').value = project.id;
    $('projectTitle').value = project.title;
    $('projectDescription').value = project.description;
    $('projectBudget').value = project.budget;
    $('projectDeadline').value = project.deadline || '';
    $('formPageTitle').textContent = 'Edit Project';
    $('saveProjectButton').innerHTML = 'Save Changes <span>→</span>';
    switchView('create');
  }

  function openDetails(id) {
    const project = projects.find((item) => item.id === Number(id));
    if (!project) return;
    $('projectDetails').innerHTML = `<article class="details-card">
      <div class="details-top"><div><h2>${escapeHTML(project.title)}</h2><p>Project ID: ${project.id} &nbsp;·&nbsp; Posted ${formatDate(project.postedDate)}</p><div style="margin-top:12px">${statusMarkup(project.status)}</div></div>
      <div class="details-actions"><button class="button button-light" data-action="edit" data-id="${project.id}">✎ Edit project</button><button class="button button-primary" data-action="status" data-id="${project.id}">Update status</button></div></div>
      <div class="detail-grid"><div class="detail-item"><span>PROJECT BUDGET</span><strong>${formatMoney(project.budget)}</strong></div><div class="detail-item"><span>DEADLINE</span><strong>${formatDate(project.deadline)}</strong></div><div class="detail-item"><span>PROJECT STATUS</span><strong>${escapeHTML(project.status)}</strong></div></div>
      <div class="description-block"><h3>Project description</h3><p>${escapeHTML(project.description)}</p></div>
    </article>`;
    switchView('details');
  }

  function handleSubmit(event) {
    event.preventDefault();
    const title = $('projectTitle').value.trim();
    const description = $('projectDescription').value.trim();
    const budget = Number($('projectBudget').value);
    const deadline = $('projectDeadline').value;
    const existingId = Number($('projectId').value);
    const error = $('formError');
    error.textContent = '';

    if (!title) return error.textContent = 'Please enter a project title.';
    if (!description) return error.textContent = 'Please enter a project description.';
    if (!Number.isFinite(budget) || budget <= 0) return error.textContent = 'Budget must be greater than zero.';
    if (deadline && deadline < dateOffset(0)) return error.textContent = 'Deadline cannot be in the past.';

    if (existingId) {
      const index = projects.findIndex((p) => p.id === existingId);
      if (index < 0) return error.textContent = 'This project could not be found.';
      projects[index] = { ...projects[index], title, description, budget, deadline };
      showToast('Project details updated successfully.');
    } else {
      const nextId = projects.reduce((max, p) => Math.max(max, Number(p.id) || 0), 0) + 1;
      projects.unshift({ id: nextId, title, description, budget, deadline, status: 'Open', postedDate: dateOffset(0) });
      showToast('Project created successfully.');
    }
    persist();
    renderDashboard();
    renderProjects();
    switchView('projects');
  }

  function updateStatus(id) {
    const project = projects.find((item) => item.id === Number(id));
    if (!project) return;
    const nextStatus = window.prompt(`Update project status:\n${statuses.join(' / ')}`, project.status);
    if (nextStatus === null) return;
    const normalized = statuses.find((status) => status.toLowerCase() === nextStatus.trim().toLowerCase());
    if (!normalized) return showToast('Choose Open, In Progress, Completed or Cancelled.');
    project.status = normalized;
    persist();
    renderDashboard();
    renderProjects();
    openDetails(project.id);
    showToast('Project status updated successfully.');
  }

  document.addEventListener('click', (event) => {
    const nav = event.target.closest('[data-view]');
    if (nav) return switchView(nav.dataset.view);
    const placeholder = event.target.closest('[data-placeholder]');
    if (placeholder) return showToast(`${placeholder.dataset.placeholder} section is managed in the related team module.`);
    const action = event.target.closest('[data-action]');
    if (!action) return;
    const { action: name, id } = action.dataset;
    if (name === 'create') openCreate();
    if (name === 'projects') switchView('projects');
    if (name === 'details') openDetails(id);
    if (name === 'edit') openEdit(id);
    if (name === 'status') updateStatus(id);
  });

  $('projectForm').addEventListener('submit', handleSubmit);
  $('projectSearch').addEventListener('input', renderProjects);
  $('statusFilter').addEventListener('change', renderProjects);
  $('mobileMenu').addEventListener('click', () => $('sidebar').classList.toggle('open'));
  $('todayLabel').textContent = new Date().toLocaleDateString('en-GB', { weekday: 'short', day: '2-digit', month: 'short', year: 'numeric' });
  $('projectDeadline').min = dateOffset(0);
  renderDashboard();
})();
