resource "github_repository_environment" "deploy" {
  repository  = var.github_repo
  environment = var.environment

  wait_timer = var.deploy_delay
  
  # If no Reviewer --->  Remove the block
  dynamic "reviewers" {
    for_each = length(var.github_reviewers_ids) > 0 ? [1] : []
    content {
      users = var.github_reviewers_ids
    }
  }
  deployment_branch_policy {
    protected_branches     = false
    custom_branch_policies = true
  }

}

resource "github_repository_environment_deployment_policy" "deploy" {
  repository     = github_repository_environment.deploy.repository
  environment   = github_repository_environment.deploy.environment
  branch_pattern = var.restrict_deploy_branch_pattern
}


resource "github_actions_environment_variable" "deploy" {
  for_each      = var.github_vars
  repository    = github_repository_environment.deploy.repository
  environment   = github_repository_environment.deploy.environment
  variable_name = each.key
  value         = each.value
}


resource "github_actions_environment_secret" "deploy" {
  for_each = {
    AWS_DEPLOY_ROLE_ARN  = var.deploy_role_arn
  }

  repository  = github_repository_environment.deploy.repository
  environment = github_repository_environment.deploy.environment
  secret_name = each.key
  value       = each.value
}