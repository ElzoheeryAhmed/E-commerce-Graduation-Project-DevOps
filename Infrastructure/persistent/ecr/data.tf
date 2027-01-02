locals {
  github_repo_vars = {
    AWS_REGION     = aws_ecr_repository.ecommerce_repo.region
    ECR_ACCOUNT_ID = aws_ecr_repository.ecommerce_repo.registry_id
    ECR_REPOSITORY = aws_ecr_repository.ecommerce_repo.name
    HEALTH_ENDPOINT= var.health_endpoint
    READY_ENDPOINT = var.ready_endpoint
  }
}