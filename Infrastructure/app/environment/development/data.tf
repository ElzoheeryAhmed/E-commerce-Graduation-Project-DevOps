locals {
  env_short = {
    Development = "dev"
    Staging     = "stg"
    Production  = "prod"
  }[var.environment]

  prefix = lower("${var.project_name}-${local.env_short}")
}

data "aws_ecr_repository" "ecr_repo" {
  name = var.project_name
}

data "aws_ecr_image" "latest" {
  repository_name = data.aws_ecr_repository.ecr_repo.name
  most_recent     = true
}


locals {
  github_env_vars = {
    AWS_REGION      = var.region
    TASK_FAMILY     = module.compute.task_family
    CONTAINER_NAME  = module.compute.container_name
    ECS_CLUSTER     = module.compute.ecs_cluster_name
    ECS_SERVICE     = module.compute.ecs_service_name
  }

}

